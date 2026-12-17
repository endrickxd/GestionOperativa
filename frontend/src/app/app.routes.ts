import { Routes } from '@angular/router';
import { authGuard, rolGuard } from './core/guards';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Iniciar sesión · Gestión Operativa',
    loadComponent: () => import('./pages/login.component').then(m => m.LoginComponent)
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then(m => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'inicio' },
      { path: 'inicio', title: 'Inicio', loadComponent: () => import('./pages/dashboard.component').then(m => m.DashboardComponent) },
      { path: 'productos', title: 'Productos', loadComponent: () => import('./pages/productos.component').then(m => m.ProductosComponent) },
      { path: 'clientes', title: 'Clientes', loadComponent: () => import('./pages/clientes.component').then(m => m.ClientesComponent) },
      { path: 'inventario', title: 'Inventario', loadComponent: () => import('./pages/inventario.component').then(m => m.InventarioComponent) },
      { path: 'facturas', title: 'Facturas', loadComponent: () => import('./pages/facturas.component').then(m => m.FacturasComponent) },
      {
        path: 'facturas/nueva', title: 'Nueva factura',
        canActivate: [rolGuard('Administrador', 'Operador')],
        loadComponent: () => import('./pages/factura-nueva.component').then(m => m.FacturaNuevaComponent)
      },
      { path: 'facturas/:id', title: 'Factura', loadComponent: () => import('./pages/factura-detalle.component').then(m => m.FacturaDetalleComponent) },
      {
        path: 'reportes', title: 'Reportes',
        canActivate: [rolGuard('Administrador', 'Auditor')],
        loadComponent: () => import('./pages/reportes.component').then(m => m.ReportesComponent)
      },
      {
        path: 'usuarios', title: 'Usuarios',
        canActivate: [rolGuard('Administrador')],
        loadComponent: () => import('./pages/usuarios.component').then(m => m.UsuariosComponent)
      },
      { path: 'cuenta', title: 'Mi cuenta', loadComponent: () => import('./pages/cuenta.component').then(m => m.CuentaComponent) }
    ]
  },
  { path: '**', redirectTo: 'inicio' }
];
