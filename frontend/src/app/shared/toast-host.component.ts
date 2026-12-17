import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../core/toast.service';
import { IconComponent } from './icon.component';

@Component({
  selector: 'app-toast-host',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toasts" aria-live="polite">
      @for (t of svc.toasts(); track t.id) {
        <div class="toast" [class.toast-ok]="t.tipo === 'ok'" [class.toast-error]="t.tipo === 'error'" role="status">
          <app-icon [name]="t.tipo === 'ok' ? 'check' : t.tipo === 'error' ? 'alerta' : 'info'" />
          <span>{{ t.texto }}</span>
          <button type="button" class="toast-x" (click)="svc.cerrar(t.id)" aria-label="Cerrar"><app-icon name="cerrar" [size]="14" /></button>
        </div>
      }
    </div>`
})
export class ToastHostComponent {
  protected readonly svc = inject(ToastService);
}
