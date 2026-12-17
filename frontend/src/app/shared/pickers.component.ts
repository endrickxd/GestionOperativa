import { ChangeDetectionStrategy, Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, debounceTime, distinctUntilChanged, switchMap, of, catchError } from 'rxjs';
import { ApiService } from '../core/api.service';
import { Cliente, Producto, TipoItem } from '../core/models';
import { IconComponent } from './icon.component';

/** Buscador con lista desplegable de productos (consulta al servidor mientras se escribe). */
@Component({
  selector: 'app-producto-picker',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="picker" (focusout)="cerrarLuego()">
      <div class="search">
        <app-icon name="buscar" />
        <input class="input" type="text" [placeholder]="placeholder()" autocomplete="off"
               [value]="texto()" (focus)="abrir()" (input)="escribir($any($event.target).value)" />
      </div>
      @if (abierto()) {
        <ul class="picker-list">
          @for (p of resultados(); track p.id) {
            <li><button type="button" (mousedown)="elegir(p)">
              <span><strong>{{ p.nombre }}</strong><small class="muted"> · {{ p.codigo }}</small></span>
              <span class="badge" [class.badge-red]="p.stockActual === 0" [class.badge-green]="p.stockActual > 0">{{ p.stockActual }} {{ p.unidad }}</span>
            </button></li>
          } @empty { <li class="picker-empty">{{ cargando() ? 'Buscando…' : 'Sin resultados' }}</li> }
        </ul>
      }
    </div>`
})
export class ProductoPickerComponent {
  private readonly api = inject(ApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tipo = input<TipoItem | ''>('');
  readonly placeholder = input('Buscar producto por nombre o código…');
  readonly elegido = output<Producto>();

  protected readonly texto = signal('');
  protected readonly abierto = signal(false);
  protected readonly cargando = signal(false);
  protected readonly resultados = signal<Producto[]>([]);
  private readonly q$ = new Subject<string>();

  constructor() {
    this.q$.pipe(
      debounceTime(250), distinctUntilChanged(),
      switchMap(q => {
        this.cargando.set(true);
        return this.api.productos({ buscar: q, tipo: this.tipo(), pagina: 1, tamanoPagina: 8 }).pipe(catchError(() => of(null)));
      }),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(r => { this.cargando.set(false); this.resultados.set(r?.items ?? []); });
  }

  protected abrir() { this.abierto.set(true); this.q$.next(this.texto()); }
  protected escribir(v: string) { this.texto.set(v); this.abierto.set(true); this.q$.next(v.trim()); }
  protected cerrarLuego() { setTimeout(() => this.abierto.set(false), 120); }
  protected elegir(p: Producto) {
    this.texto.set('');
    this.abierto.set(false);
    this.elegido.emit(p);
  }
}

@Component({
  selector: 'app-cliente-picker',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="picker" (focusout)="cerrarLuego()">
      <div class="search">
        <app-icon name="buscar" />
        <input class="input" type="text" placeholder="Buscar cliente por nombre o identificación…" autocomplete="off"
               [value]="texto()" (focus)="abrir()" (input)="escribir($any($event.target).value)" />
      </div>
      @if (abierto()) {
        <ul class="picker-list">
          @for (c of resultados(); track c.id) {
            <li><button type="button" (mousedown)="elegir(c)">
              <span><strong>{{ c.nombre }}</strong><small class="muted"> · {{ c.identificacion }}</small></span>
            </button></li>
          } @empty { <li class="picker-empty">{{ cargando() ? 'Buscando…' : 'Sin resultados' }}</li> }
        </ul>
      }
    </div>`
})
export class ClientePickerComponent {
  private readonly api = inject(ApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly elegido = output<Cliente>();
  protected readonly texto = signal('');
  protected readonly abierto = signal(false);
  protected readonly cargando = signal(false);
  protected readonly resultados = signal<Cliente[]>([]);
  private readonly q$ = new Subject<string>();

  constructor() {
    this.q$.pipe(
      debounceTime(250), distinctUntilChanged(),
      switchMap(q => {
        this.cargando.set(true);
        return this.api.clientes({ buscar: q, pagina: 1, tamanoPagina: 8 }).pipe(catchError(() => of(null)));
      }),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(r => { this.cargando.set(false); this.resultados.set(r?.items ?? []); });
  }

  protected abrir() { this.abierto.set(true); this.q$.next(this.texto()); }
  protected escribir(v: string) { this.texto.set(v); this.abierto.set(true); this.q$.next(v.trim()); }
  protected cerrarLuego() { setTimeout(() => this.abierto.set(false), 120); }
  protected elegir(c: Cliente) {
    this.texto.set('');
    this.abierto.set(false);
    this.elegido.emit(c);
  }
}
