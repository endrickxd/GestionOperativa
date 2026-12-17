import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-paginator',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (total() > 0) {
      <div class="paginator">
        <span class="muted">{{ desde() }}–{{ hasta() }} de {{ total() }}</span>
        <div class="paginator-btns">
          <button type="button" class="btn btn-ghost btn-icon" [disabled]="pagina() <= 1" (click)="cambiar.emit(pagina() - 1)" aria-label="Anterior">
            <app-icon name="izq" />
          </button>
          <span class="paginator-num">{{ pagina() }} / {{ totalPaginas() }}</span>
          <button type="button" class="btn btn-ghost btn-icon" [disabled]="pagina() >= totalPaginas()" (click)="cambiar.emit(pagina() + 1)" aria-label="Siguiente">
            <app-icon name="der" />
          </button>
        </div>
      </div>
    }`
})
export class PaginatorComponent {
  readonly pagina = input.required<number>();
  readonly tamano = input.required<number>();
  readonly total = input.required<number>();
  readonly totalPaginas = input.required<number>();
  readonly cambiar = output<number>();
  protected readonly desde = computed(() => (this.pagina() - 1) * this.tamano() + 1);
  protected readonly hasta = computed(() => Math.min(this.pagina() * this.tamano(), this.total()));
}
