import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConfirmService } from '../core/confirm.service';
import { ToastService } from '../core/toast.service';
import { aplicarErroresServidor, leerError } from '../core/api-error';
import { Cliente, Paged } from '../core/models';
import { FieldComponent } from '../shared/field.component';
import { IconComponent } from '../shared/icon.component';
import { ModalComponent } from '../shared/modal.component';
import { PaginatorComponent } from '../shared/paginator.component';

@Component({
  selector: 'app-clientes',
  imports: [ReactiveFormsModule, FieldComponent, IconComponent, ModalComponent, PaginatorComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Clientes</h1><p class="muted">Directorio de clientes para facturación</p></div>
      @if (puedeEditar()) {
        <button class="btn btn-primary" type="button" (click)="nuevo()"><app-icon name="mas" /> Nuevo cliente</button>
      }
    </div>

    <div class="card">
      <div class="toolbar">
        <div class="search">
          <app-icon name="buscar" />
          <input class="input" type="search" placeholder="Buscar por nombre o identificación…" (input)="buscarTexto($any($event.target).value)" />
        </div>
      </div>
      <div class="table-wrap" [class.loading]="cargando()">
        <table class="table">
          <thead><tr><th>Nombre</th><th>Identificación</th><th>Correo</th><th>Teléfono</th><th class="actions-col"></th></tr></thead>
          <tbody>
            @for (c of datos().items; track c.id) {
              <tr>
                <td><strong>{{ c.nombre }}</strong></td>
                <td><code>{{ c.identificacion }}</code></td>
                <td>{{ c.email || '—' }}</td>
                <td>{{ c.telefono || '—' }}</td>
                <td class="actions-col">
                  @if (puedeEditar()) {
                    <button class="btn btn-ghost btn-icon" type="button" (click)="editar(c)" aria-label="Editar"><app-icon name="editar" /></button>
                  }
                  @if (esAdmin()) {
                    <button class="btn btn-ghost btn-icon text-danger" type="button" (click)="desactivar(c)" aria-label="Desactivar"><app-icon name="papelera" /></button>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">{{ cargando() ? 'Cargando…' : 'No se encontraron clientes.' }}</td></tr>
            }
          </tbody>
        </table>
      </div>
      <app-paginator [pagina]="datos().pagina" [tamano]="datos().tamanoPagina" [total]="datos().total" [totalPaginas]="datos().totalPaginas" (cambiar)="ir($event)" />
    </div>

    @if (modal()) {
      <app-modal [titulo]="editando() ? 'Editar cliente' : 'Nuevo cliente'" (cerrar)="modal.set(false)">
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate class="form-grid">
          <app-field class="span-2" label="Nombre completo o razón social" [control]="form.controls.nombre" [required]="true">
            <input class="input" formControlName="nombre" maxlength="150" />
          </app-field>
          <app-field label="Identificación" [control]="form.controls.identificacion" [required]="true" [hint]="editando() ? 'No se puede modificar' : 'Cédula, RUC o NIT'">
            <input class="input" formControlName="identificacion" maxlength="20" />
          </app-field>
          <app-field label="Teléfono" [control]="form.controls.telefono">
            <input class="input" formControlName="telefono" maxlength="20" inputmode="tel" />
          </app-field>
          <app-field class="span-2" label="Correo electrónico" [control]="form.controls.email">
            <input class="input" type="email" formControlName="email" maxlength="150" />
          </app-field>
          @if (errorForm()) { <div class="alert alert-error span-2"><app-icon name="alerta" /> {{ errorForm() }}</div> }
          <div class="modal-actions span-2">
            <button class="btn btn-ghost" type="button" (click)="modal.set(false)">Cancelar</button>
            <button class="btn btn-primary" type="submit" [disabled]="guardando()">{{ guardando() ? 'Guardando…' : 'Guardar' }}</button>
          </div>
        </form>
      </app-modal>
    }`
})
export class ClientesComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly destroyRef = inject(DestroyRef);

  protected readonly puedeEditar = computed(() => this.auth.tieneRol('Administrador', 'Operador'));
  protected readonly esAdmin = computed(() => this.auth.tieneRol('Administrador'));

  protected readonly datos = signal<Paged<Cliente>>({ items: [], total: 0, pagina: 1, tamanoPagina: 10, totalPaginas: 0 });
  protected readonly cargando = signal(false);
  protected readonly modal = signal(false);
  protected readonly editando = signal<Cliente | null>(null);
  protected readonly guardando = signal(false);
  protected readonly errorForm = signal('');

  private buscar = '';
  private pagina = 1;
  private readonly texto$ = new Subject<string>();

  protected readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(150)]],
    identificacion: ['', [Validators.required, Validators.maxLength(20), Validators.pattern(/^[A-Za-z0-9-]+$/)]],
    email: ['', [Validators.email, Validators.maxLength(150)]],
    telefono: ['', [Validators.pattern(/^[0-9+\-\s()]{7,20}$/)]]
  });

  constructor() {
    this.texto$.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(t => { this.buscar = t; this.pagina = 1; this.cargar(); });
    this.cargar();
  }

  protected buscarTexto(t: string) { this.texto$.next(t.trim()); }
  protected ir(p: number) { this.pagina = p; this.cargar(); }

  private cargar() {
    this.cargando.set(true);
    this.api.clientes({ buscar: this.buscar, pagina: this.pagina, tamanoPagina: 10 }).subscribe({
      next: d => { this.datos.set(d); this.cargando.set(false); },
      error: () => this.cargando.set(false)
    });
  }

  protected nuevo() {
    this.editando.set(null);
    this.errorForm.set('');
    this.form.reset({ nombre: '', identificacion: '', email: '', telefono: '' });
    this.form.controls.identificacion.enable();
    this.modal.set(true);
  }

  protected editar(c: Cliente) {
    this.editando.set(c);
    this.errorForm.set('');
    this.form.reset({ nombre: c.nombre, identificacion: c.identificacion, email: c.email ?? '', telefono: c.telefono ?? '' });
    this.form.controls.identificacion.disable();
    this.modal.set(true);
  }

  protected guardar() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    const email = v.email.trim() || null;
    const telefono = v.telefono.trim() || null;
    this.guardando.set(true);
    this.errorForm.set('');
    const e = this.editando();
    const op = e
      ? this.api.actualizarCliente(e.id, { nombre: v.nombre.trim(), email, telefono })
      : this.api.crearCliente({ nombre: v.nombre.trim(), identificacion: v.identificacion.trim(), email, telefono });
    op.subscribe({
      next: () => {
        this.guardando.set(false);
        this.modal.set(false);
        this.toast.ok(e ? 'Cliente actualizado.' : 'Cliente creado.');
        this.cargar();
      },
      error: err => {
        this.guardando.set(false);
        const r = leerError(err);
        aplicarErroresServidor(this.form, r.campos);
        this.errorForm.set(r.mensaje);
      }
    });
  }

  protected async desactivar(c: Cliente) {
    const r = await this.confirm.pedir({
      titulo: 'Desactivar cliente',
      mensaje: `¿Desactivar a "${c.nombre}"? Sus facturas anteriores se conservan.`,
      confirmar: 'Desactivar', peligro: true
    });
    if (!r.ok) return;
    this.api.desactivarCliente(c.id).subscribe({
      next: () => { this.toast.ok('Cliente desactivado.'); this.cargar(); },
      error: err => this.toast.error(leerError(err).mensaje)
    });
  }
}
