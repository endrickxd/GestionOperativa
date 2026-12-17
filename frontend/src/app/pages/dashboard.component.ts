import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { AlertaStock, Dashboard } from '../core/models';
import { IconComponent } from '../shared/icon.component';

@Component({
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, RouterLink, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div>
        <h1>Hola, {{ primerNombre() }}</h1>
        <p class="muted">Resumen de la operación</p>
      </div>
      @if (puedeFacturar()) {
        <a class="btn btn-primary" routerLink="/facturas/nueva"><app-icon name="mas" /> Nueva factura</a>
      }
    </div>

    @if (d(); as r) {
      <div class="stats">
        <div class="card stat">
          <span class="stat-icon tone-indigo"><app-icon name="dinero" /></span>
          <div><small>Ventas de hoy</small><strong>{{ r.ventasHoy | currency:'USD':'symbol':'1.2-2' }}</strong><em>{{ r.facturasHoy }} facturas</em></div>
        </div>
        <div class="card stat">
          <span class="stat-icon tone-green"><app-icon name="reporte" /></span>
          <div><small>Ventas del mes</small><strong>{{ r.ventasMes | currency:'USD':'symbol':'1.2-2' }}</strong><em>{{ r.facturasMes }} facturas</em></div>
        </div>
        <div class="card stat">
          <span class="stat-icon tone-blue"><app-icon name="caja" /></span>
          <div><small>Valor del inventario</small><strong>{{ r.valorInventario | currency:'USD':'symbol':'1.2-2' }}</strong><em>{{ r.productosActivos }} ítems activos</em></div>
        </div>
        <a class="card stat stat-link" routerLink="/inventario" [class.stat-warn]="r.productosEnAlerta > 0">
          <span class="stat-icon" [class.tone-red]="r.productosEnAlerta > 0" [class.tone-green]="r.productosEnAlerta === 0"><app-icon name="alerta" /></span>
          <div><small>Alertas de stock</small><strong>{{ r.productosEnAlerta }}</strong><em>{{ r.productosEnAlerta === 0 ? 'Todo en orden' : 'Ver detalle' }}</em></div>
        </a>
      </div>

      <div class="grid-2">
        <section class="card">
          <header class="card-head"><h2>Ventas de los últimos días</h2></header>
          @if (barras().length) {
            <svg class="chart" viewBox="0 0 640 220" role="img" aria-label="Ventas diarias">
              @for (l of lineasGuia(); track l.y) {
                <line [attr.x1]="40" [attr.x2]="630" [attr.y1]="l.y" [attr.y2]="l.y" class="chart-grid" />
                <text [attr.x]="34" [attr.y]="l.y + 4" text-anchor="end" class="chart-axis">{{ l.texto }}</text>
              }
              @for (b of barras(); track b.fecha) {
                <rect [attr.x]="b.x" [attr.y]="b.y" [attr.width]="b.w" [attr.height]="b.h" rx="3" class="chart-bar">
                  <title>{{ b.fecha }}: {{ b.total | currency:'USD':'symbol':'1.2-2' }} ({{ b.facturas }} fact.)</title>
                </rect>
                @if (b.etiqueta) { <text [attr.x]="b.x + b.w / 2" y="212" text-anchor="middle" class="chart-axis">{{ b.etiqueta }}</text> }
              }
            </svg>
          } @else { <p class="empty">Aún no hay ventas registradas.</p> }
        </section>

        <section class="card">
          <header class="card-head"><h2>Más vendidos</h2></header>
          @if (r.topProductos.length) {
            <ul class="rank">
              @for (t of r.topProductos; track t.nombre) {
                <li>
                  <div class="rank-row"><span>{{ t.nombre }}</span><strong>{{ t.cantidad | number }} u.</strong></div>
                  <div class="rank-bar"><span [style.width.%]="(t.cantidad / maxTop()) * 100"></span></div>
                </li>
              }
            </ul>
          } @else { <p class="empty">Sin datos todavía.</p> }
        </section>
      </div>

      <div class="grid-2">
        <section class="card">
          <header class="card-head"><h2>Últimas facturas</h2><a routerLink="/facturas" class="link">Ver todas</a></header>
          @if (r.ultimasFacturas.length) {
            <table class="table table-compact">
              <tbody>
                @for (f of r.ultimasFacturas; track f.id) {
                  <tr class="row-link" [routerLink]="['/facturas', f.id]">
                    <td><strong>{{ f.numero }}</strong><br><small class="muted">{{ f.fecha | date:'dd/MM/yyyy HH:mm' }}</small></td>
                    <td>{{ f.cliente }}</td>
                    <td class="num">
                      @if (f.anulada) { <span class="badge badge-red">Anulada</span> }
                      @else { {{ f.total | currency:'USD':'symbol':'1.2-2' }} }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          } @else { <p class="empty">Todavía no hay facturas.</p> }
        </section>

        <section class="card">
          <header class="card-head"><h2>Stock bajo el mínimo</h2><a routerLink="/inventario" class="link">Gestionar</a></header>
          @if (alertas().length) {
            <ul class="alert-list">
              @for (a of alertas().slice(0, 6); track a.productoId) {
                <li>
                  <div><strong>{{ a.nombre }}</strong><br><small class="muted">{{ a.codigo }}</small></div>
                  <div class="alert-qty">
                    <span class="badge" [class.badge-red]="a.agotado" [class.badge-amber]="!a.agotado">{{ a.agotado ? 'Agotado' : a.stockActual + ' / ' + a.stockMinimo }}</span>
                  </div>
                </li>
              }
            </ul>
          } @else { <p class="empty">Ningún producto bajo el mínimo.</p> }
        </section>
      </div>
    } @else if (cargando()) {
      <div class="stats">@for (i of [1,2,3,4]; track i) { <div class="card skeleton" style="height:96px"></div> }</div>
    } @else {
      <div class="card empty">No se pudo cargar el resumen.</div>
    }`
})
export class DashboardComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  protected readonly d = signal<Dashboard | null>(null);
  protected readonly alertas = signal<AlertaStock[]>([]);
  protected readonly cargando = signal(true);

  protected readonly primerNombre = computed(() => (this.auth.sesion()?.nombre ?? '').split(' ')[0]);
  protected readonly puedeFacturar = computed(() => this.auth.tieneRol('Administrador', 'Operador'));
  protected readonly maxTop = computed(() => Math.max(1, ...(this.d()?.topProductos ?? []).map(t => t.cantidad)));

  private readonly maximo = computed(() => {
    const m = Math.max(0, ...(this.d()?.ventasDiarias ?? []).map(v => v.total));
    if (m === 0) return 1;
    const mag = Math.pow(10, Math.floor(Math.log10(m)));
    return Math.ceil(m / mag) * mag;
  });

  protected readonly lineasGuia = computed(() => {
    const max = this.maximo();
    return [0, 0.25, 0.5, 0.75, 1].map(f => ({
      y: 190 - f * 170,
      texto: Math.round(max * f).toLocaleString('en-US')
    }));
  });

  protected readonly barras = computed(() => {
    const datos = this.d()?.ventasDiarias ?? [];
    if (!datos.length) return [];
    const max = this.maximo();
    const ancho = 590 / datos.length;
    const w = Math.max(4, ancho * 0.64);
    const cada = Math.ceil(datos.length / 8);
    return datos.map((v, i) => {
      const h = (v.total / max) * 170;
      return {
        fecha: v.fecha, total: v.total, facturas: v.facturas,
        x: 40 + i * ancho + (ancho - w) / 2, w,
        h: Math.max(v.total > 0 ? 2 : 0, h), y: 190 - Math.max(v.total > 0 ? 2 : 0, h),
        etiqueta: i % cada === 0 ? v.fecha.slice(5) : ''
      };
    });
  });

  constructor() {
    this.api.dashboard().subscribe({
      next: d => { this.d.set(d); this.cargando.set(false); },
      error: () => this.cargando.set(false)
    });
    this.api.alertas().subscribe({ next: a => this.alertas.set(a) });
  }
}
