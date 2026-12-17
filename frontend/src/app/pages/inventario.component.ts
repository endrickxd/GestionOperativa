import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { aplicarErroresServidor, leerError } from '../core/api-error';
import { AlertaStock, Movimiento, Paged, Producto, TipoMovimiento } from '../core/models';
import { FieldComponent } from '../shared/field.component';
import { IconComponent } from '../shared/icon.component';
import { ModalComponent } from '../shared/modal.component';
import { PaginatorComponent } from '../shared/paginator.component';
import { ProductoPickerComponent } from '../shared/pickers.component';

@Component({
  selector: 'app-inventario',
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe, FieldComponent, IconComponent, ModalComponent, PaginatorComponent, ProductoPickerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-head">
      <div><h1>Inventario</h1><p class="muted">Movimientos de stock y alertas de mínimo</p></div>
      <div class="head-actions">
        @if (puedeExportar()) {
          <button class="btn btn-ghost" type="button" (click)="exportar()"><app-icon name="descargar" /> CSV</button>
        }
        @if (puedeMover()) {
          <button class="btn btn-primary" type="button" (click)="abrir('Entrada')"><app-icon name="mas" /> Registrar movimiento</button>
        }
      </div>
    </div>

    <div class="tabs">
      <button type="button" class="tab" [class.activo]="vista() === 'movimientos'" (click)="vista.set('movimientos')">Movimientos</button>
      <button type="button" class="tab" [class.activo]="vista() === 'alertas'" (click)="vista.set('alertas')">
        Alertas @if (alertas().length) { <span class="badge badge-red">{{ alertas().length }}</span> }
      </button>
    </div>

    @if (vista() === 'movimientos') {
      <div class="card">
        <div class="toolbar">
          <select class="input select" (change)="cambiarTipo($any($event.target).value)">
            <option value="">Todos los tipos</option>
            <option value="Entrada">Entradas</option>
            <option value="Salida">Salidas</option>
            <option value="Ajuste">Ajustes</option>
          </select>
          <label class="inline-field">Desde <input class="input" type="date" (change)="cambiarFecha('desde', $any($event.target).value)" /></label>
          <label class="inline-field">Hasta <input class="input" type="date" (change)="cambiarFecha('hasta', $any($event.target).value)" /></label>
        </div>
        <div class="table-wrap" [class.loading]="cargando()">
          <table class="table">
            <thead><tr><th>Fecha</th><th>Producto</th><th>Tipo</th><th class="num">Cantidad</th><th class="num">Stock resultante</th><th>Motivo</th><th>Usuario</th></tr></thead>
            <tbody>
              @for (m of datos().items; track m.id) {
                <tr>
                  <td>{{ m.fecha | date:'dd/MM/yyyy HH:mm' }}</td>
                  <td><strong>{{ m.nombreProducto }}</strong><br><small class="muted">{{ m.codigoProducto }}</small></td>
                  <td><span class="badge" [class.badge-green]="m.tipo === 'Entrada'" [class.badge-red]="m.tipo === 'Salida'" [class.badge-blue]="m.tipo === 'Ajuste'">{{ m.tipo }}</span></td>
                  <td class="num" [class.text-ok]="m.cantidad > 0" [class.text-danger]="m.cantidad < 0">{{ m.cantidad > 0 ? '+' : '' }}{{ m.cantidad | number }}</td>
                  <td class="num">{{ m.stockResultante | number }}</td>
                  <td>{{ m.motivo || '—' }}</td>
                  <td>{{ m.usuario }}</td>
                </tr>
              } @empty {
                <tr><td colspan="7" class="empty">{{ cargando() ? 'Cargando…' : 'No hay movimientos con esos filtros.' }}</td></tr>
              }
            </tbody>
          </table>
        </div>
        <app-paginator [pagina]="datos().pagina" [tamano]="datos().tamanoPagina" [total]="datos().total" [totalPaginas]="datos().totalPaginas" (cambiar)="ir($event)" />
      </div>
    } @else {
      <div class="card">
        <div class="table-wrap">
          <table class="table">
            <thead><tr><th>Código</th><th>Producto</th><th class="num">Stock</th><th class="num">Mínimo</th><th class="num">Faltante</th><th>Estado</th><th class="actions-col"></th></tr></thead>
            <tbody>
              @for (a of alertas(); track a.productoId) {
                <tr>
                  <td><code>{{ a.codigo }}</code></td>
                  <td><strong>{{ a.nombre }}</strong></td>
                  <td class="num">{{ a.stockActual | number }}</td>
                  <td class="num">{{ a.stockMinimo | number }}</td>
                  <td class="num">{{ a.faltante | number }}</td>
                  <td><span class="badge" [class.badge-red]="a.agotado" [class.badge-amber]="!a.agotado">{{ a.agotado ? 'Agotado' : 'Bajo mínimo' }}</span></td>
                  <td class="actions-col">
                    @if (puedeMover()) { <button class="btn btn-ghost" type="button" (click)="reponer(a)">Reponer</button> }
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="7" class="empty">Todo el inventario está sobre su mínimo. 🎉</td></tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    }

    @if (modal()) {
      <app-modal titulo="Registrar movimiento" (cerrar)="modal.set(false)">
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate class="form-grid">
          <div class="span-2 segmented" role="tablist">
            @for (t of tiposDisponibles(); track t) {
              <button type="button" [class.activo]="tipoMov() === t" (click)="cambiarTipoMov(t)">{{ t }}</button>
            }
          </div>

          <div class="span-2 field" [class.invalid]="form.controls.productoId.touched && !producto()">
            <span class="field-label">Producto<b class="req">*</b></span>
            @if (producto(); as p) {
              <div class="selected">
                <div><strong>{{ p.nombre }}</strong><br><small class="muted">{{ p.codigo }} · Stock actual: {{ p.stockActual | number }} {{ p.unidad }}</small></div>
                <button type="button" class="btn btn-ghost btn-icon" (click)="quitarProducto()" aria-label="Quitar"><app-icon name="cerrar" /></button>
              </div>
            } @else {
              <app-producto-picker (elegido)="elegirProducto($event)" />
              @if (form.controls.productoId.touched) { <span class="field-error">Selecciona un producto.</span> }
            }
          </div>

          @if (tipoMov() === 'Ajuste') {
            <app-field class="span-2" label="Nuevo stock (conteo real)" [control]="form.controls.cantidad" [required]="true" hint="El sistema registra la diferencia como ajuste">
              <input class="input" type="number" min="0" step="1" formControlName="cantidad" />
            </app-field>
          } @else {
            <app-field class="span-2" [label]="tipoMov() === 'Entrada' ? 'Cantidad que ingresa' : 'Cantidad que sale'" [control]="form.controls.cantidad" [required]="true">
              <input class="input" type="number" min="1" step="1" formControlName="cantidad" />
            </app-field>
          }
          <app-field class="span-2" label="Motivo" [control]="form.controls.motivo" [required]="tipoMov() === 'Ajuste'"
                     [hint]="tipoMov() === 'Ajuste' ? 'Obligatorio en ajustes' : 'Opcional: compra, merma, consumo interno…'">
            <input class="input" formControlName="motivo" maxlength="300" />
          </app-field>

          @if (errorForm()) { <div class="alert alert-error span-2"><app-icon name="alerta" /> {{ errorForm() }}</div> }
          <div class="modal-actions span-2">
            <button class="btn btn-ghost" type="button" (click)="modal.set(false)">Cancelar</button>
            <button class="btn btn-primary" type="submit" [disabled]="guardando()">{{ guardando() ? 'Guardando…' : 'Registrar' }}</button>
          </div>
        </form>
      </app-modal>
    }`
})
export class InventarioComponent {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly puedeMover = computed(() => this.auth.tieneRol('Administrador', 'Operador'));
  protected readonly puedeExportar = computed(() => this.auth.tieneRol('Administrador', 'Auditor'));
  protected readonly tiposDisponibles = computed<TipoMovimiento[]>(() =>
    this.auth.tieneRol('Administrador') ? ['Entrada', 'Salida', 'Ajuste'] : ['Entrada', 'Salida']);

  protected readonly vista = signal<'movimientos' | 'alertas'>('movimientos');
  protected readonly datos = signal<Paged<Movimiento>>({ items: [], total: 0, pagina: 1, tamanoPagina: 15, totalPaginas: 0 });
  protected readonly alertas = signal<AlertaStock[]>([]);
  protected readonly cargando = signal(false);

  protected readonly modal = signal(false);
  protected readonly tipoMov = signal<TipoMovimiento>('Entrada');
  protected readonly producto = signal<Producto | null>(null);
  protected readonly guardando = signal(false);
  protected readonly errorForm = signal('');

  private filtros: { tipo: string; desde: string; hasta: string } = { tipo: '', desde: '', hasta: '' };
  private pagina = 1;

  protected readonly form = this.fb.group({
    productoId: [0, [Validators.min(1)]],
    cantidad: [1, [Validators.required, Validators.min(1), Validators.max(100000)]],
    motivo: ['', [Validators.maxLength(300)]]
  });

  constructor() {
    this.cargar();
    this.cargarAlertas();
  }

  private params() {
    return { productoId: null, tipo: this.filtros.tipo, desde: this.filtros.desde, hasta: this.filtros.hasta, pagina: this.pagina, tamanoPagina: 15 };
  }

  private cargar() {
    this.cargando.set(true);
    this.api.movimientos(this.params()).subscribe({
      next: d => { this.datos.set(d); this.cargando.set(false); },
      error: () => this.cargando.set(false)
    });
  }

  private cargarAlertas() { this.api.alertas().subscribe(a => this.alertas.set(a)); }

  protected cambiarTipo(t: string) { this.filtros.tipo = t; this.pagina = 1; this.cargar(); }
  protected cambiarFecha(campo: 'desde' | 'hasta', v: string) { this.filtros[campo] = v; this.pagina = 1; this.cargar(); }
  protected ir(p: number) { this.pagina = p; this.cargar(); }

  protected exportar() {
    this.api.movimientosCsv({ ...this.params(), pagina: null, tamanoPagina: null }).subscribe({
      next: r => this.api.descargar(r, 'movimientos.csv'),
      error: e => this.toast.error(leerError(e).mensaje)
    });
  }

  protected abrir(tipo: TipoMovimiento, p: Producto | null = null) {
    this.tipoMov.set(tipo);
    this.producto.set(p);
    this.errorForm.set('');
    this.form.reset({ productoId: p?.id ?? 0, cantidad: tipo === 'Ajuste' ? 0 : 1, motivo: '' });
    this.aplicarValidadores();
    this.modal.set(true);
  }

  protected reponer(a: AlertaStock) {
    this.abrir('Entrada', {
      id: a.productoId, codigo: a.codigo, nombre: a.nombre, descripcion: null, tipo: 'Producto', unidad: 'u.',
      precioVenta: 0, stockActual: a.stockActual, stockMinimo: a.stockMinimo, bajoMinimo: true, activo: true
    });
  }

  protected cambiarTipoMov(t: TipoMovimiento) {
    this.tipoMov.set(t);
    this.form.patchValue({ cantidad: t === 'Ajuste' ? 0 : 1 });
    this.aplicarValidadores();
  }

  private aplicarValidadores() {
    const ajuste = this.tipoMov() === 'Ajuste';
    this.form.controls.cantidad.setValidators([Validators.required, Validators.min(ajuste ? 0 : 1), Validators.max(1000000)]);
    this.form.controls.motivo.setValidators(ajuste ? [Validators.required, Validators.minLength(3), Validators.maxLength(300)] : [Validators.maxLength(300)]);
    this.form.controls.cantidad.updateValueAndValidity();
    this.form.controls.motivo.updateValueAndValidity();
  }

  protected elegirProducto(p: Producto) {
    this.producto.set(p);
    this.form.patchValue({ productoId: p.id });
  }

  protected quitarProducto() {
    this.producto.set(null);
    this.form.patchValue({ productoId: 0 });
  }

  protected guardar() {
    this.form.markAllAsTouched();
    if (this.form.invalid || !this.producto()) return;
    const v = this.form.getRawValue();
    const motivo = v.motivo.trim() || null;
    const id = v.productoId;
    const cant = Number(v.cantidad);
    const t = this.tipoMov();
    const op = t === 'Entrada' ? this.api.entrada(id, cant, motivo)
      : t === 'Salida' ? this.api.salida(id, cant, motivo)
      : this.api.ajuste(id, cant, motivo ?? '');
    this.guardando.set(true);
    this.errorForm.set('');
    op.subscribe({
      next: m => {
        this.guardando.set(false);
        this.modal.set(false);
        this.toast.ok(`${t} registrada. Stock resultante: ${m.stockResultante}.`);
        this.pagina = 1;
        this.cargar();
        this.cargarAlertas();
      },
      error: err => {
        this.guardando.set(false);
        const r = leerError(err);
        aplicarErroresServidor(this.form, r.campos);
        this.errorForm.set(r.mensaje);
      }
    });
  }
}
