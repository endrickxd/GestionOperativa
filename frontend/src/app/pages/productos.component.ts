import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConfirmService } from '../core/confirm.service';
import { ToastService } from '../core/toast.service';
import { aplicarErroresServidor, leerError } from '../core/api-error';
import { Paged, Producto, TipoItem } from '../core/models';
import { FieldComponent } from '../shared/field.component';
import { IconComponent } from '../shared/icon.component';
import { ModalComponent } from '../shared/modal.component';
import { PaginatorComponent } from '../shared/paginator.component';

@Component({
  selector: 'app-productos',
  imports: [ReactiveFormsModule, CurrencyPipe, DecimalPipe, FieldComponent, IconComponent, ModalComponent, PaginatorComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Productos e insumos</h1><p class="muted">Catálogo con control de stock</p></div>
      @if (puedeEditar()) {
        <button class="btn btn-primary" type="button" (click)="nuevo()"><app-icon name="mas" /> Nuevo</button>
      }
    </div>

    <div class="card">
      <div class="toolbar">
        <div class="search">
          <app-icon name="buscar" />
          <input class="input" type="search" placeholder="Buscar por código o nombre…" (input)="buscarTexto($any($event.target).value)" />
        </div>
        <select class="input select" (change)="cambiarTipo($any($event.target).value)">
          <option value="">Todos los tipos</option>
          <option value="Producto">Productos</option>
          <option value="Insumo">Insumos</option>
        </select>
        <label class="check"><input type="checkbox" (change)="cambiarBajo($any($event.target).checked)" /> Solo bajo mínimo</label>
      </div>

      <div class="table-wrap" [class.loading]="cargando()">
        <table class="table">
          <thead>
            <tr><th>Código</th><th>Nombre</th><th>Tipo</th><th class="num">Precio</th><th class="num">Stock</th><th class="num">Mínimo</th><th class="actions-col"></th></tr>
          </thead>
          <tbody>
            @for (p of datos().items; track p.id) {
              <tr>
                <td><code>{{ p.codigo }}</code></td>
                <td><strong>{{ p.nombre }}</strong>@if (p.descripcion) { <br><small class="muted">{{ p.descripcion }}</small> }</td>
                <td><span class="badge" [class.badge-blue]="p.tipo === 'Producto'" [class.badge-gray]="p.tipo === 'Insumo'">{{ p.tipo }}</span></td>
                <td class="num">{{ p.tipo === 'Producto' ? (p.precioVenta | currency:'USD':'symbol':'1.2-2') : '—' }}</td>
                <td class="num">
                  <span class="badge" [class.badge-red]="p.stockActual === 0" [class.badge-amber]="p.bajoMinimo && p.stockActual > 0" [class.badge-green]="!p.bajoMinimo">
                    {{ p.stockActual | number }} {{ p.unidad }}
                  </span>
                </td>
                <td class="num">{{ p.stockMinimo | number }}</td>
                <td class="actions-col">
                  @if (puedeEditar()) {
                    <button class="btn btn-ghost btn-icon" type="button" (click)="editar(p)" aria-label="Editar"><app-icon name="editar" /></button>
                  }
                  @if (esAdmin()) {
                    <button class="btn btn-ghost btn-icon text-danger" type="button" (click)="desactivar(p)" aria-label="Desactivar"><app-icon name="papelera" /></button>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="7" class="empty">{{ cargando() ? 'Cargando…' : 'No se encontraron productos.' }}</td></tr>
            }
          </tbody>
        </table>
      </div>
      <app-paginator [pagina]="datos().pagina" [tamano]="datos().tamanoPagina" [total]="datos().total" [totalPaginas]="datos().totalPaginas" (cambiar)="ir($event)" />
    </div>

    @if (modal()) {
      <app-modal [titulo]="editando() ? 'Editar ' + editando()!.codigo : 'Nuevo producto o insumo'" (cerrar)="cerrar()">
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate class="form-grid">
          <app-field label="Código" [control]="form.controls.codigo" [required]="true" hint="Letras, números y guiones">
            <input class="input" formControlName="codigo" maxlength="30" style="text-transform:uppercase" />
          </app-field>
          <app-field label="Tipo" [control]="form.controls.tipo" [required]="true">
            <select class="input select" formControlName="tipo">
              <option value="Producto">Producto (se vende)</option>
              <option value="Insumo">Insumo (uso interno)</option>
            </select>
          </app-field>
          <app-field class="span-2" label="Nombre" [control]="form.controls.nombre" [required]="true">
            <input class="input" formControlName="nombre" maxlength="150" />
          </app-field>
          <app-field class="span-2" label="Descripción" [control]="form.controls.descripcion">
            <textarea class="input" rows="2" formControlName="descripcion" maxlength="500"></textarea>
          </app-field>
          <app-field label="Unidad" [control]="form.controls.unidad" [required]="true" hint="Ej. unidad, kg, litro">
            <input class="input" formControlName="unidad" maxlength="20" />
          </app-field>
          <app-field label="Precio de venta" [control]="form.controls.precioVenta" [required]="true" [hint]="form.controls.tipo.value === 'Insumo' ? 'Puede ser 0 en insumos' : ''">
            <input class="input" type="number" step="0.01" min="0" formControlName="precioVenta" />
          </app-field>
          <app-field label="Stock mínimo" [control]="form.controls.stockMinimo" [required]="true" hint="Debajo de este valor se genera una alerta">
            <input class="input" type="number" step="1" min="0" formControlName="stockMinimo" />
          </app-field>
          @if (!editando()) { <p class="muted span-2"><app-icon name="info" [size]="14" /> El stock inicial se carga después con una entrada de inventario.</p> }

          @if (errorForm()) { <div class="alert alert-error span-2"><app-icon name="alerta" /> {{ errorForm() }}</div> }
          <div class="modal-actions span-2">
            <button class="btn btn-ghost" type="button" (click)="cerrar()">Cancelar</button>
            <button class="btn btn-primary" type="submit" [disabled]="guardando()">{{ guardando() ? 'Guardando…' : 'Guardar' }}</button>
          </div>
        </form>
      </app-modal>
    }`
})
export class ProductosComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly destroyRef = inject(DestroyRef);

  protected readonly puedeEditar = computed(() => this.auth.tieneRol('Administrador', 'Operador'));
  protected readonly esAdmin = computed(() => this.auth.tieneRol('Administrador'));

  protected readonly datos = signal<Paged<Producto>>({ items: [], total: 0, pagina: 1, tamanoPagina: 10, totalPaginas: 0 });
  protected readonly cargando = signal(false);
  protected readonly modal = signal(false);
  protected readonly editando = signal<Producto | null>(null);
  protected readonly guardando = signal(false);
  protected readonly errorForm = signal('');

  private buscar = '';
  private tipo: TipoItem | '' = '';
  private soloBajo = false;
  private pagina = 1;
  private readonly texto$ = new Subject<string>();

  protected readonly form = this.fb.group({
    codigo: ['', [Validators.required, Validators.maxLength(30), Validators.pattern(/^[A-Za-z0-9-]+$/)]],
    nombre: ['', [Validators.required, Validators.maxLength(150)]],
    descripcion: ['', [Validators.maxLength(500)]],
    tipo: ['Producto' as TipoItem, [Validators.required]],
    unidad: ['unidad', [Validators.required, Validators.maxLength(20)]],
    precioVenta: [0, [Validators.required, Validators.min(0), Validators.max(999999.99)]],
    stockMinimo: [0, [Validators.required, Validators.min(0), Validators.max(1000000)]]
  });

  constructor() {
    this.texto$.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(t => { this.buscar = t; this.pagina = 1; this.cargar(); });
    this.cargar();

    // Un producto a la venta necesita precio mayor a 0 (igual que en el servidor)
    this.form.controls.tipo.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.validarPrecio());
  }

  private validarPrecio() {
    const c = this.form.controls.precioVenta;
    const base = [Validators.required, Validators.min(this.form.controls.tipo.value === 'Producto' ? 0.01 : 0), Validators.max(999999.99)];
    c.setValidators(base);
    c.updateValueAndValidity();
  }

  protected buscarTexto(t: string) { this.texto$.next(t.trim()); }
  protected cambiarTipo(t: string) { this.tipo = t as TipoItem | ''; this.pagina = 1; this.cargar(); }
  protected cambiarBajo(v: boolean) { this.soloBajo = v; this.pagina = 1; this.cargar(); }
  protected ir(p: number) { this.pagina = p; this.cargar(); }

  private cargar() {
    this.cargando.set(true);
    this.api.productos({ buscar: this.buscar, tipo: this.tipo, soloBajoMinimo: this.soloBajo, pagina: this.pagina, tamanoPagina: 10 }).subscribe({
      next: d => { this.datos.set(d); this.cargando.set(false); },
      error: () => this.cargando.set(false)
    });
  }

  protected nuevo() {
    this.editando.set(null);
    this.errorForm.set('');
    this.form.reset({ codigo: '', nombre: '', descripcion: '', tipo: 'Producto', unidad: 'unidad', precioVenta: 0, stockMinimo: 0 });
    this.form.controls.codigo.enable();
    this.validarPrecio();
    this.modal.set(true);
  }

  protected editar(p: Producto) {
    this.editando.set(p);
    this.errorForm.set('');
    this.form.reset({
      codigo: p.codigo, nombre: p.nombre, descripcion: p.descripcion ?? '', tipo: p.tipo,
      unidad: p.unidad, precioVenta: p.precioVenta, stockMinimo: p.stockMinimo
    });
    this.form.controls.codigo.disable();
    this.validarPrecio();
    this.modal.set(true);
  }

  protected cerrar() { this.modal.set(false); }

  protected guardar() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    const base = {
      nombre: v.nombre.trim(), descripcion: v.descripcion.trim() || null, tipo: v.tipo,
      unidad: v.unidad.trim(), precioVenta: Number(v.precioVenta), stockMinimo: Number(v.stockMinimo)
    };
    this.guardando.set(true);
    this.errorForm.set('');
    const e = this.editando();
    const op = e
      ? this.api.actualizarProducto(e.id, base)
      : this.api.crearProducto({ codigo: v.codigo.trim().toUpperCase(), ...base });
    op.subscribe({
      next: () => {
        this.guardando.set(false);
        this.modal.set(false);
        this.toast.ok(e ? 'Producto actualizado.' : 'Producto creado.');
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

  protected async desactivar(p: Producto) {
    const r = await this.confirm.pedir({
      titulo: 'Desactivar producto',
      mensaje: `¿Desactivar "${p.nombre}"? Dejará de aparecer en el catálogo, pero su historial se conserva.`,
      confirmar: 'Desactivar', peligro: true
    });
    if (!r.ok) return;
    this.api.desactivarProducto(p.id).subscribe({
      next: () => { this.toast.ok('Producto desactivado.'); this.cargar(); },
      error: err => this.toast.error(leerError(err).mensaje)
    });
  }
}
