import { ChangeDetectionStrategy, Component, HostListener, input, output } from '@angular/core';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-modal',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="overlay" (mousedown)="cerrar.emit()">
      <div class="modal" [class.modal-lg]="ancho() === 'lg'" role="dialog" aria-modal="true" [attr.aria-label]="titulo()" (mousedown)="$event.stopPropagation()">
        <header class="modal-head">
          <h2>{{ titulo() }}</h2>
          <button type="button" class="btn btn-ghost btn-icon" (click)="cerrar.emit()" aria-label="Cerrar"><app-icon name="cerrar" /></button>
        </header>
        <div class="modal-body"><ng-content /></div>
      </div>
    </div>`
})
export class ModalComponent {
  readonly titulo = input.required<string>();
  readonly ancho = input<'md' | 'lg'>('md');
  readonly cerrar = output<void>();

  @HostListener('document:keydown.escape')
  protected esc() { this.cerrar.emit(); }
}
