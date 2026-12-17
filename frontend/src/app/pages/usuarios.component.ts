import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConfirmService } from '../core/confirm.service';
import { ToastService } from '../core/toast.service';
import { aplicarErroresServidor, leerError } from '../core/api-error';
import { Rol, Usuario } from '../core/models';
import { passwordFuerte } from '../core/validators';
import { FieldComponent } from '../shared/field.component';
import { IconComponent } from '../shared/icon.component';
import { ModalComponent } from '../shared/modal.component';

@Component({
  selector: 'app-usuarios',
  imports: [ReactiveFormsModule, DatePipe, FieldComponent, IconComponent, ModalComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Usuarios</h1><p class="muted">Cuentas y permisos por rol</p></div>
      <button class="btn btn-primary" type="button" (click)="nuevo()"><app-icon name="mas" /> Nuevo usuario</button>
    </div>

    <div class="card">
      <div class="table-wrap" [class.loading]="cargando()">
        <table class="table">
          <thead><tr><th>Nombre</th><th>Correo</th><th>Rol</th><th>Estado</th><th>Creado</th><th class="actions-col"></th></tr></thead>
          <tbody>
            @for (u of usuarios(); track u.id) {
              <tr>
                <td><strong>{{ u.nombreCompleto }}</strong>@if (esYo(u)) { <span class="badge badge-gray">Tú</span> }</td>
                <td>{{ u.email }}</td>
                <td><span class="badge" [class.badge-blue]="u.rol === 'Administrador'" [class.badge-green]="u.rol === 'Operador'" [class.badge-amber]="u.rol === 'Auditor'">{{ u.rol }}</span></td>
                <td><span class="badge" [class.badge-green]="u.activo" [class.badge-red]="!u.activo">{{ u.activo ? 'Activo' : 'Inactivo' }}</span></td>
                <td>{{ u.creadoEn | date:'dd/MM/yyyy' }}</td>
                <td class="actions-col">
                  <button class="btn btn-ghost btn-icon" type="button" (click)="editar(u)" aria-label="Editar"><app-icon name="editar" /></button>
                  <button class="btn btn-ghost btn-icon" type="button" (click)="clave(u)" aria-label="Restablecer contraseña"><app-icon name="llave" /></button>
                  @if (!esYo(u)) {
                    <button class="btn btn-ghost" type="button" (click)="alternar(u)">{{ u.activo ? 'Desactivar' : 'Activar' }}</button>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="empty">{{ cargando() ? 'Cargando…' : 'Sin usuarios.' }}</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>

    @if (modal() === 'usuario') {
      <app-modal [titulo]="editando() ? 'Editar usuario' : 'Nuevo usuario'" (cerrar)="modal.set(null)">
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate class="form-grid">
          <app-field class="span-2" label="Nombre completo" [control]="form.controls.nombreCompleto" [required]="true">
            <input class="input" formControlName="nombreCompleto" maxlength="120" />
          </app-field>
          <app-field class="span-2" label="Correo electrónico" [control]="form.controls.email" [required]="true">
            <input class="input" type="email" formControlName="email" maxlength="150" />
          </app-field>
          <app-field label="Rol" [control]="form.controls.rol" [required]="true">
            <select class="input select" formControlName="rol">
              <option value="Administrador">Administrador</option>
              <option value="Operador">Operador</option>
              <option value="Auditor">Auditor</option>
            </select>
          </app-field>
          @if (!editando()) {
            <app-field label="Contraseña inicial" [control]="form.controls.password" [required]="true" hint="8+ caracteres, mayúscula, minúscula y número">
              <input class="input" type="password" formControlName="password" autocomplete="new-password" />
            </app-field>
          }
          @if (errorForm()) { <div class="alert alert-error span-2"><app-icon name="alerta" /> {{ errorForm() }}</div> }
          <div class="modal-actions span-2">
            <button class="btn btn-ghost" type="button" (click)="modal.set(null)">Cancelar</button>
            <button class="btn btn-primary" type="submit" [disabled]="guardando()">{{ guardando() ? 'Guardando…' : 'Guardar' }}</button>
          </div>
        </form>
      </app-modal>
    }

    @if (modal() === 'clave') {
      <app-modal [titulo]="'Restablecer contraseña de ' + editando()?.nombreCompleto" (cerrar)="modal.set(null)">
        <form [formGroup]="formClave" (ngSubmit)="guardarClave()" novalidate class="form-grid">
          <app-field class="span-2" label="Nueva contraseña" [control]="formClave.controls.password" [required]="true" hint="8+ caracteres, mayúscula, minúscula y número">
            <input class="input" type="password" formControlName="password" autocomplete="new-password" />
          </app-field>
          @if (errorForm()) { <div class="alert alert-error span-2"><app-icon name="alerta" /> {{ errorForm() }}</div> }
          <div class="modal-actions span-2">
            <button class="btn btn-ghost" type="button" (click)="modal.set(null)">Cancelar</button>
            <button class="btn btn-primary" type="submit" [disabled]="guardando()">Restablecer</button>
          </div>
        </form>
      </app-modal>
    }`
})
export class UsuariosComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly cargando = signal(false);
  protected readonly modal = signal<'usuario' | 'clave' | null>(null);
  protected readonly editando = signal<Usuario | null>(null);
  protected readonly guardando = signal(false);
  protected readonly errorForm = signal('');

  protected readonly form = this.fb.group({
    nombreCompleto: ['', [Validators.required, Validators.maxLength(120)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
    rol: ['Operador' as Rol, [Validators.required]],
    password: ['', [Validators.required, passwordFuerte]]
  });

  protected readonly formClave = this.fb.group({
    password: ['', [Validators.required, passwordFuerte]]
  });

  constructor() { this.cargar(); }

  protected esYo(u: Usuario) { return u.email.toLowerCase() === this.auth.sesion()?.email.toLowerCase(); }

  private cargar() {
    this.cargando.set(true);
    this.api.usuarios().subscribe({
      next: u => { this.usuarios.set(u); this.cargando.set(false); },
      error: () => this.cargando.set(false)
    });
  }

  protected nuevo() {
    this.editando.set(null);
    this.errorForm.set('');
    this.form.reset({ nombreCompleto: '', email: '', rol: 'Operador', password: '' });
    this.form.controls.email.enable();
    this.form.controls.password.enable();
    this.modal.set('usuario');
  }

  protected editar(u: Usuario) {
    this.editando.set(u);
    this.errorForm.set('');
    this.form.reset({ nombreCompleto: u.nombreCompleto, email: u.email, rol: u.rol, password: '' });
    this.form.controls.email.disable();
    this.form.controls.password.disable();
    this.modal.set('usuario');
  }

  protected guardar() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    const e = this.editando();
    this.guardando.set(true);
    this.errorForm.set('');
    const op = e
      ? this.api.actualizarUsuario(e.id, { nombreCompleto: v.nombreCompleto.trim(), rol: v.rol })
      : this.api.crearUsuario({ nombreCompleto: v.nombreCompleto.trim(), email: v.email.trim(), password: v.password, rol: v.rol });
    op.subscribe({
      next: () => {
        this.guardando.set(false);
        this.modal.set(null);
        this.toast.ok(e ? 'Usuario actualizado.' : 'Usuario creado.');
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

  protected clave(u: Usuario) {
    this.editando.set(u);
    this.errorForm.set('');
    this.formClave.reset({ password: '' });
    this.modal.set('clave');
  }

  protected guardarClave() {
    if (this.formClave.invalid) { this.formClave.markAllAsTouched(); return; }
    this.guardando.set(true);
    this.api.passwordUsuario(this.editando()!.id, this.formClave.getRawValue().password).subscribe({
      next: () => { this.guardando.set(false); this.modal.set(null); this.toast.ok('Contraseña restablecida.'); },
      error: err => { this.guardando.set(false); this.errorForm.set(leerError(err).mensaje); }
    });
  }

  protected async alternar(u: Usuario) {
    const r = await this.confirm.pedir({
      titulo: u.activo ? 'Desactivar usuario' : 'Activar usuario',
      mensaje: u.activo
        ? `${u.nombreCompleto} no podrá iniciar sesión y su sesión actual se cerrará.`
        : `${u.nombreCompleto} podrá volver a iniciar sesión.`,
      confirmar: u.activo ? 'Desactivar' : 'Activar', peligro: u.activo
    });
    if (!r.ok) return;
    this.api.estadoUsuario(u.id, !u.activo).subscribe({
      next: () => { this.toast.ok('Estado actualizado.'); this.cargar(); },
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }
}
