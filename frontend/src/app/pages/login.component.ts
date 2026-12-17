import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { leerError } from '../core/api-error';
import { FieldComponent } from '../shared/field.component';
import { IconComponent } from '../shared/icon.component';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, FieldComponent, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="login-wrap">
      <section class="login-hero">
        <span class="brand-logo brand-logo-lg"><app-icon name="reporte" [size]="30" /></span>
        <h1>Gestión Operativa</h1>
        <p>Facturación, inventario y reportes en un solo lugar, con permisos por rol.</p>
        <ul class="hero-list">
          <li><app-icon name="check" /> Control de stock con alertas de mínimo</li>
          <li><app-icon name="check" /> Facturas con recibo en PDF</li>
          <li><app-icon name="check" /> Reportes y exportación a CSV</li>
        </ul>
      </section>

      <section class="login-panel">
        <form class="login-card" [formGroup]="form" (ngSubmit)="entrar()" novalidate>
          <h2>Bienvenido</h2>
          <p class="muted">Ingresa con tu cuenta para continuar.</p>

          <app-field label="Correo electrónico" [control]="form.controls.email" [required]="true">
            <input class="input" type="email" formControlName="email" autocomplete="username" placeholder="usuario@empresa.com" />
          </app-field>

          <app-field label="Contraseña" [control]="form.controls.password" [required]="true">
            <span class="input-group">
              <input class="input" [type]="ver() ? 'text' : 'password'" formControlName="password" autocomplete="current-password" />
              <button type="button" class="input-addon" (click)="ver.set(!ver())" [attr.aria-label]="ver() ? 'Ocultar' : 'Mostrar'">
                <app-icon [name]="ver() ? 'ojoNo' : 'ojo'" />
              </button>
            </span>
          </app-field>

          @if (error()) { <div class="alert alert-error"><app-icon name="alerta" /> {{ error() }}</div> }

          <button class="btn btn-primary btn-block" type="submit" [disabled]="cargando()">
            {{ cargando() ? 'Ingresando…' : 'Iniciar sesión' }}
          </button>

          @if (mostrarDemo) {
            <div class="demo">
              <span class="muted">Cuentas de demostración</span>
              <div class="demo-btns">
                @for (d of demos; track d.email) {
                  <button type="button" class="chip" (click)="rellenar(d.email, d.password)">{{ d.rol }}</button>
                }
              </div>
            </div>
          }
        </form>
      </section>
    </div>`
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly ver = signal(false);
  protected readonly cargando = signal(false);
  protected readonly error = signal('');

  // Accesos rápidos solo para demostración local. Quitar en producción.
  protected readonly mostrarDemo = true;
  protected readonly demos = [
    { rol: 'Administrador', email: 'admin@gestion.com', password: 'Admin123*' },
    { rol: 'Operador', email: 'operador@gestion.com', password: 'Operador123*' },
    { rol: 'Auditor', email: 'auditor@gestion.com', password: 'Auditor123*' }
  ];

  protected readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
    password: ['', [Validators.required]]
  });

  constructor() {
    if (this.auth.autenticado()) this.router.navigate(['/inicio']);
  }

  protected rellenar(email: string, password: string) {
    this.form.setValue({ email, password });
    this.error.set('');
  }

  protected entrar() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.cargando.set(true);
    this.error.set('');
    const { email, password } = this.form.getRawValue();
    this.auth.login(email.trim(), password).subscribe({
      next: () => this.router.navigate(['/inicio']),
      error: e => {
        this.cargando.set(false);
        this.error.set(leerError(e).mensaje);
      }
    });
  }
}
