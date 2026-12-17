import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ApiService } from '../core/api.service';
import { ToastService } from '../core/toast.service';
import { leerError } from '../core/api-error';
import { StockValorizado, TopProducto, VentasReporte } from '../core/models';
import { IconComponent } from '../shared/icon.component';

function iso(d: Date): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

@Component({
  selector: 'app-reportes',
  imports: [CurrencyPipe, DecimalPipe, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Reportes</h1><p class="muted">Ventas, productos más vendidos y stock valorizado</p></div>
    </div>

    <div class="tabs">
      <button type="button" class="tab" [class.activo]="vista() === 'ventas'" (click)="vista.set('ventas')">Ventas</button>
      <button type="button" class="tab" [class.activo]="vista() === 'stock'" (click)="abrirStock()">Stock valorizado</button>
    </div>

    @if (vista() === 'ventas') {
      <div class="card">
        <div class="toolbar">
          <label class="inline-field">Desde <input class="input" type="date" [value]="desde()" [max]="hasta()" (change)="desde.set($any($event.target).value)" /></label>
          <label class="inline-field">Hasta <input class="input" type="date" [value]="hasta()" [min]="desde()" (change)="hasta.set($any($event.target).value)" /></label>
          <button class="btn btn-primary" type="button" (click)="consultar()" [disabled]="cargando() || !rangoValido()">Consultar</button>
          <button class="btn btn-ghost" type="button" (click)="csvVentas()" [disabled]="!rangoValido()"><app-icon name="descargar" /> CSV</button>
        </div>
        @if (!rangoValido()) { <p class="field-error">La fecha inicial no puede ser posterior a la final.</p> }
      </div>

      @if (ventas(); as v) {
        <div class="stats">
          <div class="card stat"><div><small>Facturas vigentes</small><strong>{{ v.totalFacturas | number }}</strong></div></div>
          <div class="card stat"><div><small>Subtotal</small><strong>{{ v.totalSubtotal | currency:'USD':'symbol':'1.2-2' }}</strong></div></div>
          <div class="card stat"><div><small>IVA</small><strong>{{ v.totalIva | currency:'USD':'symbol':'1.2-2' }}</strong></div></div>
          <div class="card stat"><div><small>Total vendido</small><strong>{{ v.total | currency:'USD':'symbol':'1.2-2' }}</strong></div></div>
        </div>
        <div class="grid-2">
          <section class="card">
            <header class="card-head"><h2>Detalle por día</h2></header>
            <div class="table-wrap">
              <table class="table table-compact">
                <thead><tr><th>Fecha</th><th class="num">Facturas</th><th class="num">Subtotal</th><th class="num">IVA</th><th class="num">Total</th></tr></thead>
                <tbody>
                  @for (r of v.filas; track r.fecha) {
                    <tr>
                      <td>{{ r.fecha }}</td><td class="num">{{ r.facturas }}</td>
                      <td class="num">{{ r.subtotal | currency:'USD':'symbol':'1.2-2' }}</td>
                      <td class="num">{{ r.iva | currency:'USD':'symbol':'1.2-2' }}</td>
                      <td class="num"><strong>{{ r.total | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                    </tr>
                  } @empty { <tr><td colspan="5" class="empty">Sin ventas en el período.</td></tr> }
                </tbody>
              </table>
            </div>
          </section>
          <section class="card">
            <header class="card-head"><h2>Productos más vendidos</h2></header>
            @if (top().length) {
              <ul class="rank">
                @for (t of top(); track t.nombre) {
                  <li>
                    <div class="rank-row"><span>{{ t.nombre }}</span><strong>{{ t.cantidad | number }} u. · {{ t.monto | currency:'USD':'symbol':'1.2-2' }}</strong></div>
                    <div class="rank-bar"><span [style.width.%]="(t.cantidad / maxTop()) * 100"></span></div>
                  </li>
                }
              </ul>
            } @else { <p class="empty">Sin datos en el período.</p> }
          </section>
        </div>
      } @else if (cargando()) {
        <div class="card skeleton" style="height:200px"></div>
      }
    } @else {
      <div class="card">
        <div class="toolbar">
          @if (stock(); as s) {
            <span><strong>{{ s.unidadesTotal | number }}</strong> unidades · valor total <strong>{{ s.valorTotal | currency:'USD':'symbol':'1.2-2' }}</strong></span>
          }
          <span class="spacer"></span>
          <button class="btn btn-ghost" type="button" (click)="csvStock()"><app-icon name="descargar" /> CSV</button>
        </div>
        <div class="table-wrap" [class.loading]="cargando()">
          <table class="table">
            <thead><tr><th>Código</th><th>Nombre</th><th>Tipo</th><th class="num">Stock</th><th class="num">Precio</th><th class="num">Valor</th></tr></thead>
            <tbody>
              @for (i of stock()?.items ?? []; track i.productoId) {
                <tr>
                  <td><code>{{ i.codigo }}</code></td><td>{{ i.nombre }}</td>
                  <td><span class="badge" [class.badge-blue]="i.tipo === 'Producto'" [class.badge-gray]="i.tipo !== 'Producto'">{{ i.tipo }}</span></td>
                  <td class="num">{{ i.stockActual | number }} {{ i.unidad }}</td>
                  <td class="num">{{ i.precioVenta | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td class="num"><strong>{{ i.valor | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                </tr>
              } @empty { <tr><td colspan="6" class="empty">{{ cargando() ? 'Cargando…' : 'Sin datos.' }}</td></tr> }
            </tbody>
          </table>
        </div>
      </div>
    }`
})
export class ReportesComponent {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);

  protected readonly vista = signal<'ventas' | 'stock'>('ventas');
  protected readonly desde = signal(iso(new Date(Date.now() - 29 * 86_400_000)));
  protected readonly hasta = signal(iso(new Date()));
  protected readonly cargando = signal(false);
  protected readonly ventas = signal<VentasReporte | null>(null);
  protected readonly top = signal<TopProducto[]>([]);
  protected readonly stock = signal<StockValorizado | null>(null);

  protected readonly rangoValido = computed(() => !!this.desde() && !!this.hasta() && this.desde() <= this.hasta());
  protected readonly maxTop = computed(() => Math.max(1, ...this.top().map(t => t.cantidad)));

  constructor() { this.consultar(); }

  protected consultar() {
    if (!this.rangoValido()) return;
    this.cargando.set(true);
    const f = { desde: this.desde(), hasta: this.hasta() };
    this.api.ventas(f).subscribe({
      next: v => { this.ventas.set(v); this.cargando.set(false); },
      error: e => { this.cargando.set(false); this.toast.error(leerError(e).mensaje); }
    });
    this.api.topProductos({ ...f, top: 8 }).subscribe(t => this.top.set(t));
  }

  protected abrirStock() {
    this.vista.set('stock');
    if (this.stock()) return;
    this.cargando.set(true);
    this.api.stockValorizado().subscribe({
      next: s => { this.stock.set(s); this.cargando.set(false); },
      error: e => { this.cargando.set(false); this.toast.error(leerError(e).mensaje); }
    });
  }

  protected csvVentas() {
    this.api.ventasCsv({ desde: this.desde(), hasta: this.hasta() }).subscribe({
      next: r => this.api.descargar(r, 'ventas.csv'),
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }

  protected csvStock() {
    this.api.stockCsv().subscribe({
      next: r => this.api.descargar(r, 'stock.csv'),
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }
}
