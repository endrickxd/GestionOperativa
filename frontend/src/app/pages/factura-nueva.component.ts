import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { ToastService } from '../core/toast.service';
import { leerError } from '../core/api-error';
import { Cliente, Producto } from '../core/models';
import { IconComponent } from '../shared/icon.component';
import { ClientePickerComponent, ProductoPickerComponent } from '../shared/pickers.component';

interface Linea { producto: Producto; cantidad: number; }

@Component({
  selector: 'app-factura-nueva',
  imports: [CurrencyPipe, RouterLink, IconComponent, ClientePickerComponent, ProductoPickerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Nueva factura</h1><p class="muted">Selecciona el cliente y agrega los productos</p></div>
      <a class="btn btn-ghost" routerLink="/facturas">Cancelar</a>
    </div>

    <div class="invoice-layout">
      <div class="stack">
        <section class="card">
          <header class="card-head"><h2>1. Cliente</h2></header>
          @if (cliente(); as c) {
            <div class="selected">
              <div><strong>{{ c.nombre }}</strong><br><small class="muted">{{ c.identificacion }}{{ c.email ? ' · ' + c.email : '' }}</small></div>
              <button type="button" class="btn btn-ghost btn-icon" (click)="cliente.set(null)" aria-label="Cambiar cliente"><app-icon name="cerrar" /></button>
            </div>
          } @else {
            <app-cliente-picker (elegido)="cliente.set($event); errorGeneral.set('')" />
            @if (intento() && !cliente()) { <span class="field-error">Selecciona un cliente.</span> }
          }
        </section>

        <section class="card">
          <header class="card-head"><h2>2. Productos</h2></header>
          <app-producto-picker tipo="Producto" placeholder="Buscar producto para agregar…" (elegido)="agregar($event)" />

          @if (lineas().length) {
            <div class="table-wrap mt">
              <table class="table table-lines">
                <thead><tr><th>Producto</th><th class="num">Precio</th><th class="num">Cantidad</th><th class="num">Subtotal</th><th class="actions-col"></th></tr></thead>
                <tbody>
                  @for (l of lineas(); track l.producto.id; let i = $index) {
                    <tr>
                      <td><strong>{{ l.producto.nombre }}</strong><br><small class="muted">{{ l.producto.codigo }} · Disponible: {{ l.producto.stockActual }}</small></td>
                      <td class="num">{{ l.producto.precioVenta | currency:'USD':'symbol':'1.2-2' }}</td>
                      <td class="num">
                        <input class="input input-qty" [class.input-error]="errorLinea(l)" type="number" min="1" step="1"
                               [max]="l.producto.stockActual" [value]="l.cantidad" (input)="cambiarCantidad(i, $any($event.target).value)" />
                        @if (errorLinea(l); as e) { <small class="field-error">{{ e }}</small> }
                      </td>
                      <td class="num">{{ l.producto.precioVenta * l.cantidad | currency:'USD':'symbol':'1.2-2' }}</td>
                      <td class="actions-col"><button class="btn btn-ghost btn-icon text-danger" type="button" (click)="quitar(i)" aria-label="Quitar"><app-icon name="papelera" /></button></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          } @else {
            <p class="empty">Aún no agregaste productos.</p>
            @if (intento()) { <span class="field-error">Agrega al menos un producto.</span> }
          }
        </section>
      </div>

      <aside class="card summary">
        <h2>Resumen</h2>
        <dl class="totals">
          <div><dt>Subtotal</dt><dd>{{ subtotal() | currency:'USD':'symbol':'1.2-2' }}</dd></div>
          <div><dt>IVA ({{ iva() }}%)</dt><dd>{{ montoIva() | currency:'USD':'symbol':'1.2-2' }}</dd></div>
          <div class="total"><dt>Total</dt><dd>{{ total() | currency:'USD':'symbol':'1.2-2' }}</dd></div>
        </dl>
        @if (errorGeneral()) { <div class="alert alert-error"><app-icon name="alerta" /> {{ errorGeneral() }}</div> }
        <button class="btn btn-primary btn-block" type="button" (click)="emitir()" [disabled]="guardando()">
          {{ guardando() ? 'Emitiendo…' : 'Emitir factura' }}
        </button>
        <p class="muted small">Al emitir se descuenta el stock automáticamente. Una factura no se edita: solo puede anularse.</p>
      </aside>
    </div>`
})
export class FacturaNuevaComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly cliente = signal<Cliente | null>(null);
  protected readonly lineas = signal<Linea[]>([]);
  protected readonly iva = signal(15);
  protected readonly intento = signal(false);
  protected readonly guardando = signal(false);
  protected readonly errorGeneral = signal('');

  protected readonly subtotal = computed(() =>
    this.redondear(this.lineas().reduce((s, l) => s + l.producto.precioVenta * l.cantidad, 0)));
  protected readonly montoIva = computed(() => this.redondear(this.subtotal() * this.iva() / 100));
  protected readonly total = computed(() => this.redondear(this.subtotal() + this.montoIva()));

  constructor() {
    this.api.configuracionFacturas().subscribe(c => this.iva.set(c.porcentajeIva));
  }

  private redondear(n: number) { return Math.round((n + Number.EPSILON) * 100) / 100; }

  protected agregar(p: Producto) {
    this.errorGeneral.set('');
    this.lineas.update(ls => {
      const i = ls.findIndex(l => l.producto.id === p.id);
      if (i >= 0) return ls.map((l, k) => (k === i ? { ...l, cantidad: l.cantidad + 1 } : l));
      return [...ls, { producto: p, cantidad: 1 }];
    });
  }

  protected cambiarCantidad(i: number, valor: string) {
    const n = Math.floor(Number(valor));
    this.lineas.update(ls => ls.map((l, k) => (k === i ? { ...l, cantidad: Number.isFinite(n) ? n : 0 } : l)));
  }

  protected quitar(i: number) { this.lineas.update(ls => ls.filter((_, k) => k !== i)); }

  protected errorLinea(l: Linea): string | null {
    if (!Number.isInteger(l.cantidad) || l.cantidad < 1) return 'Mínimo 1';
    if (l.cantidad > l.producto.stockActual) return `Solo hay ${l.producto.stockActual}`;
    return null;
  }

  protected emitir() {
    this.intento.set(true);
    this.errorGeneral.set('');
    const ls = this.lineas();
    if (!this.cliente() || ls.length === 0) return;
    if (ls.some(l => this.errorLinea(l))) { this.errorGeneral.set('Corrige las cantidades marcadas.'); return; }

    this.guardando.set(true);
    this.api.crearFactura(this.cliente()!.id, ls.map(l => ({ productoId: l.producto.id, cantidad: l.cantidad }))).subscribe({
      next: f => {
        this.toast.ok(`Factura ${f.numero} emitida.`);
        this.router.navigate(['/facturas', f.id]);
      },
      error: e => {
        this.guardando.set(false);
        this.errorGeneral.set(leerError(e).mensaje);
      }
    });
  }
}
