import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { aplicarErroresServidor, leerError } from '../core/api-error';
import { coincide, passwordFuerte } from '../core/validators';
import { FieldComponent } from '../shared/field.component';
import { IconComponent } from '../shared/icon.component';

@Component({
  selector: 'app-cuenta',
  imports: [ReactiveFormsModule, FieldComponent, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head"><div><h1>Mi cuenta</h1><p class="muted">Datos de tu sesión y seguridad</p></div></div>
    <div class="grid-2">
      <section class="card">
        <header class="card-head"><h2>Perfil</h2></header>
        <dl class="profile">
          <div><dt>Nombre</dt><dd>{{ auth.sesion()?.nombre }}</dd></div>
          <div><dt>Correo</dt><dd>{{ auth.sesion()?.email }}</dd></div>
          <div><dt>Rol</dt><dd><span class="badge badge-blue">{{ auth.rol() }}</span></dd></div>
        </dl>
      </section>

      <section class="card">
        <header class="card-head"><h2>Cambiar contraseña</h2></header>
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate class="stack">
          <app-field label="Contraseña actual" [control]="form.controls.actual" [required]="true">
            <input class="input" type="password" formControlName="actual" autocomplete="current-password" />
          </app-field>
          <app-field label="Nueva contraseña" [control]="form.controls.nueva" [required]="true" hint="8+ caracteres, mayúscula, minúscula y número">
            <input class="input" type="password" formControlName="nueva" autocomplete="new-password" />
          </app-field>
          <app-field label="Repite la nueva contraseña" [control]="form.controls.repetir" [required]="true">
            <input class="input" type="password" formControlName="repetir" autocomplete="new-password" />
          </app-field>
          @if (form.hasError('coincide') && form.controls.repetir.touched) { <span class="field-error">Las contraseñas no coinciden.</span> }
          @if (error()) { <div class="alert alert-error"><app-icon name="alerta" /> {{ error() }}</div> }
          <button class="btn btn-primary" type="submit" [disabled]="guardando()">{{ guardando() ? 'Guardando…' : 'Actualizar contraseña' }}</button>
        </form>
      </section>
    </div>`
})
export class CuentaComponent {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly guardando = signal(false);
  protected readonly error = signal('');

  protected readonly form = this.fb.group({
    actual: ['', [Validators.required]],
    nueva: ['', [Validators.required, passwordFuerte]],
    repetir: ['', [Validators.required]]
  }, { validators: coincide('nueva', 'repetir') });

  protected guardar() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    this.guardando.set(true);
    this.error.set('');
    this.api.cambiarPassword(v.actual, v.nueva).subscribe({
      next: () => {
        this.guardando.set(false);
        this.form.reset({ actual: '', nueva: '', repetir: '' });
        this.toast.ok('Contraseña actualizada.');
      },
      error: e => {
        this.guardando.set(false);
        const r = leerError(e);
        const mapa: Record<string, string[]> = {};
        if (r.campos['passwordActual']) mapa['actual'] = r.campos['passwordActual'];
        if (r.campos['passwordNueva']) mapa['nueva'] = r.campos['passwordNueva'];
        aplicarErroresServidor(this.form, mapa);
        this.error.set(r.mensaje);
      }
    });
  }
}
