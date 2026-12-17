import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { leerError } from '../core/api-error';
import { FacturaResumen, Paged } from '../core/models';
import { IconComponent } from '../shared/icon.component';
import { PaginatorComponent } from '../shared/paginator.component';

@Component({
  selector: 'app-facturas',
  imports: [RouterLink, CurrencyPipe, DatePipe, IconComponent, PaginatorComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Facturas</h1><p class="muted">Historial de ventas emitidas</p></div>
      @if (puedeCrear()) {
        <a class="btn btn-primary" routerLink="/facturas/nueva"><app-icon name="mas" /> Nueva factura</a>
      }
    </div>

    <div class="card">
      <div class="toolbar">
        <div class="search">
          <app-icon name="buscar" />
          <input class="input" type="search" placeholder="Buscar por número o cliente…" (input)="buscarTexto($any($event.target).value)" />
        </div>
        <label class="inline-field">Desde <input class="input" type="date" (change)="cambiar('desde', $any($event.target).value)" /></label>
        <label class="inline-field">Hasta <input class="input" type="date" (change)="cambiar('hasta', $any($event.target).value)" /></label>
        <select class="input select" (change)="cambiar('anulada', $any($event.target).value)">
          <option value="">Todas</option>
          <option value="false">Vigentes</option>
          <option value="true">Anuladas</option>
        </select>
      </div>
      <div class="table-wrap" [class.loading]="cargando()">
        <table class="table">
          <thead><tr><th>Número</th><th>Fecha</th><th>Cliente</th><th class="num">Subtotal</th><th class="num">IVA</th><th class="num">Total</th><th>Estado</th><th class="actions-col"></th></tr></thead>
          <tbody>
            @for (f of datos().items; track f.id) {
              <tr class="row-link" (click)="abrir(f.id)">
                <td><strong>{{ f.numero }}</strong></td>
                <td>{{ f.fecha | date:'dd/MM/yyyy HH:mm' }}</td>
                <td>{{ f.cliente }}</td>
                <td class="num">{{ f.subtotal | currency:'USD':'symbol':'1.2-2' }}</td>
                <td class="num">{{ f.iva | currency:'USD':'symbol':'1.2-2' }}</td>
                <td class="num"><strong>{{ f.total | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                <td><span class="badge" [class.badge-red]="f.anulada" [class.badge-green]="!f.anulada">{{ f.anulada ? 'Anulada' : 'Vigente' }}</span></td>
                <td class="actions-col" (click)="$event.stopPropagation()">
                  <button class="btn btn-ghost btn-icon" type="button" (click)="pdf(f)" aria-label="Abrir PDF"><app-icon name="descargar" /></button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="8" class="empty">{{ cargando() ? 'Cargando…' : 'No se encontraron facturas.' }}</td></tr>
            }
          </tbody>
        </table>
      </div>
      <app-paginator [pagina]="datos().pagina" [tamano]="datos().tamanoPagina" [total]="datos().total" [totalPaginas]="datos().totalPaginas" (cambiar)="ir($event)" />
    </div>`
})
export class FacturasComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly puedeCrear = computed(() => this.auth.tieneRol('Administrador', 'Operador'));
  protected readonly datos = signal<Paged<FacturaResumen>>({ items: [], total: 0, pagina: 1, tamanoPagina: 10, totalPaginas: 0 });
  protected readonly cargando = signal(false);

  private f = { buscar: '', desde: '', hasta: '', anulada: '' };
  private pagina = 1;
  private readonly texto$ = new Subject<string>();

  constructor() {
    this.texto$.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(t => { this.f.buscar = t; this.pagina = 1; this.cargar(); });
    this.cargar();
  }

  protected buscarTexto(t: string) { this.texto$.next(t.trim()); }
  protected cambiar(campo: 'desde' | 'hasta' | 'anulada', v: string) { this.f[campo] = v; this.pagina = 1; this.cargar(); }
  protected ir(p: number) { this.pagina = p; this.cargar(); }
  protected abrir(id: number) { this.router.navigate(['/facturas', id]); }

  private cargar() {
    this.cargando.set(true);
    this.api.facturas({ ...this.f, pagina: this.pagina, tamanoPagina: 10 }).subscribe({
      next: d => { this.datos.set(d); this.cargando.set(false); },
      error: () => this.cargando.set(false)
    });
  }

  protected pdf(f: FacturaResumen) {
    this.api.facturaPdf(f.id).subscribe({
      next: r => this.api.abrirPdf(r),
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }
}
