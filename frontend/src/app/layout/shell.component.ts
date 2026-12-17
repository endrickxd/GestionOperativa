import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../core/auth.service';
import { Rol } from '../core/models';
import { IconComponent } from '../shared/icon.component';

interface Item { ruta: string; texto: string; icono: string; roles?: Rol[]; }

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="shell" [class.nav-abierto]="menuAbierto()">
      <aside class="sidebar">
        <div class="brand">
          <span class="brand-logo"><app-icon name="reporte" [size]="20" /></span>
          <div><strong>Gestión Operativa</strong><small>Facturación e inventario</small></div>
        </div>
        <nav class="nav">
          @for (i of items(); track i.ruta) {
            <a class="nav-link" [routerLink]="i.ruta" routerLinkActive="activo">
              <app-icon [name]="i.icono" /> <span>{{ i.texto }}</span>
            </a>
          }
        </nav>
        <div class="sidebar-foot">
          <a class="nav-link" routerLink="/cuenta" routerLinkActive="activo"><app-icon name="cuenta" /> <span>Mi cuenta</span></a>
          <button type="button" class="nav-link" (click)="auth.logout()"><app-icon name="salir" /> <span>Cerrar sesión</span></button>
        </div>
      </aside>
      <div class="scrim" (click)="menuAbierto.set(false)"></div>

      <div class="main">
        <header class="topbar">
          <button type="button" class="btn btn-ghost btn-icon menu-btn" (click)="menuAbierto.set(!menuAbierto())" aria-label="Menú">
            <app-icon name="menu" />
          </button>
          <div class="topbar-spacer"></div>
          <button type="button" class="btn btn-ghost btn-icon" (click)="alternarTema()" [attr.aria-label]="oscuro() ? 'Tema claro' : 'Tema oscuro'">
            <app-icon [name]="oscuro() ? 'sol' : 'luna'" />
          </button>
          <div class="user-chip">
            <span class="avatar">{{ iniciales() }}</span>
            <div class="user-info"><strong>{{ auth.sesion()?.nombre }}</strong><small>{{ auth.rol() }}</small></div>
          </div>
        </header>
        <main class="content"><router-outlet /></main>
      </div>
    </div>`
})
export class ShellComponent {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly menuAbierto = signal(false);
  protected readonly oscuro = signal(document.documentElement.dataset['tema'] === 'oscuro');

  private readonly todos: Item[] = [
    { ruta: '/inicio', texto: 'Inicio', icono: 'inicio' },
    { ruta: '/facturas', texto: 'Facturas', icono: 'factura' },
    { ruta: '/productos', texto: 'Productos', icono: 'caja' },
    { ruta: '/inventario', texto: 'Inventario', icono: 'inventario' },
    { ruta: '/clientes', texto: 'Clientes', icono: 'usuarios' },
    { ruta: '/reportes', texto: 'Reportes', icono: 'reporte', roles: ['Administrador', 'Auditor'] },
    { ruta: '/usuarios', texto: 'Usuarios', icono: 'llave', roles: ['Administrador'] }
  ];

  protected readonly items = computed(() => this.todos.filter(i => !i.roles || this.auth.tieneRol(...i.roles)));
  protected readonly iniciales = computed(() =>
    (this.auth.sesion()?.nombre ?? '?').split(' ').filter(Boolean).slice(0, 2).map(p => p[0].toUpperCase()).join(''));

  constructor() {
    this.router.events.pipe(filter(e => e instanceof NavigationEnd)).subscribe(() => this.menuAbierto.set(false));
  }

  protected alternarTema() {
    const nuevo = this.oscuro() ? 'claro' : 'oscuro';
    document.documentElement.dataset['tema'] = nuevo;
    localStorage.setItem('go.tema', nuevo);
    this.oscuro.set(nuevo === 'oscuro');
  }
}
