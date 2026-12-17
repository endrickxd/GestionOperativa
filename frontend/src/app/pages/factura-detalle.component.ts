import { ChangeDetectionStrategy, Component, computed, inject, input, signal, effect } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConfirmService } from '../core/confirm.service';
import { ToastService } from '../core/toast.service';
import { leerError } from '../core/api-error';
import { Factura } from '../core/models';
import { IconComponent } from '../shared/icon.component';

@Component({
  selector: 'app-factura-detalle',
  imports: [CurrencyPipe, DatePipe, RouterLink, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div>
        <a routerLink="/facturas" class="link back"><app-icon name="izq" [size]="16" /> Facturas</a>
        <h1>{{ f()?.numero ?? 'Factura' }}</h1>
      </div>
      @if (f(); as f) {
        <div class="head-actions">
          <button class="btn btn-ghost" type="button" (click)="pdf(f.id)"><app-icon name="descargar" /> Ver PDF</button>
          @if (esAdmin() && !f.anulada) {
            <button class="btn btn-danger" type="button" (click)="anular(f)">Anular</button>
          }
        </div>
      }
    </div>

    @if (f(); as f) {
      @if (f.anulada) {
        <div class="alert alert-error"><app-icon name="alerta" /> Factura anulada. Motivo: {{ f.motivoAnulacion }}. El stock fue devuelto al inventario.</div>
      }
      <section class="card invoice">
        <div class="invoice-meta">
          <div><small>Cliente</small><strong>{{ f.clienteNombre }}</strong><span class="muted">{{ f.clienteIdentificacion }}</span></div>
          <div><small>Fecha</small><strong>{{ f.fecha | date:'dd/MM/yyyy HH:mm' }}</strong></div>
          <div><small>Vendedor</small><strong>{{ f.vendedor }}</strong></div>
          <div><small>Estado</small><span class="badge" [class.badge-red]="f.anulada" [class.badge-green]="!f.anulada">{{ f.anulada ? 'Anulada' : 'Vigente' }}</span></div>
        </div>
        <div class="table-wrap">
          <table class="table">
            <thead><tr><th>Producto</th><th class="num">Cantidad</th><th class="num">Precio unit.</th><th class="num">Subtotal</th></tr></thead>
            <tbody>
              @for (d of f.detalles; track d.productoId) {
                <tr>
                  <td>{{ d.nombreProducto }}</td>
                  <td class="num">{{ d.cantidad }}</td>
                  <td class="num">{{ d.precioUnitario | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td class="num">{{ d.subtotal | currency:'USD':'symbol':'1.2-2' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <dl class="totals totals-right">
          <div><dt>Subtotal</dt><dd>{{ f.subtotal | currency:'USD':'symbol':'1.2-2' }}</dd></div>
          <div><dt>IVA ({{ f.porcentajeIva }}%)</dt><dd>{{ f.iva | currency:'USD':'symbol':'1.2-2' }}</dd></div>
          <div class="total"><dt>Total</dt><dd>{{ f.total | currency:'USD':'symbol':'1.2-2' }}</dd></div>
        </dl>
      </section>
    } @else if (error()) {
      <div class="card empty">{{ error() }}</div>
    } @else {
      <div class="card skeleton" style="height:240px"></div>
    }`
})
export class FacturaDetalleComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  /** Viene de la ruta (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly f = signal<Factura | null>(null);
  protected readonly error = signal('');
  protected readonly esAdmin = computed(() => this.auth.tieneRol('Administrador'));

  constructor() {
    effect(() => this.cargar(Number(this.id())));
  }

  private cargar(id: number) {
    this.f.set(null);
    this.error.set('');
    this.api.factura(id).subscribe({
      next: f => this.f.set(f),
      error: e => this.error.set(leerError(e).mensaje)
    });
  }

  protected pdf(id: number) {
    this.api.facturaPdf(id).subscribe({
      next: r => this.api.abrirPdf(r),
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }

  protected async anular(f: Factura) {
    const r = await this.confirm.pedir({
      titulo: `Anular ${f.numero}`,
      mensaje: 'La factura quedará anulada y el stock de sus productos volverá al inventario. Esta acción no se puede deshacer.',
      confirmar: 'Anular factura', peligro: true, pedirMotivo: true, etiquetaMotivo: 'Motivo de la anulación'
    });
    if (!r.ok) return;
    this.api.anularFactura(f.id, r.motivo).subscribe({
      next: () => { this.toast.ok('Factura anulada.'); this.cargar(f.id); },
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }
}
