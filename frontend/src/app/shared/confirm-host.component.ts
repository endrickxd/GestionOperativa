import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ConfirmService } from '../core/confirm.service';
import { ModalComponent } from './modal.component';

@Component({
  selector: 'app-confirm-host',
  imports: [ModalComponent, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (svc.estado(); as e) {
      <app-modal [titulo]="e.titulo" (cerrar)="cancelar()">
        <p class="confirm-msg">{{ e.mensaje }}</p>
        @if (e.pedirMotivo) {
          <label class="field" [class.invalid]="tocado() && motivo().trim().length < 5">
            <span class="field-label">{{ e.etiquetaMotivo ?? 'Motivo' }}<b class="req">*</b></span>
            <textarea class="input" rows="3" maxlength="300" [ngModel]="motivo()" (ngModelChange)="motivo.set($event)"></textarea>
            @if (tocado() && motivo().trim().length < 5) { <span class="field-error">Escribe al menos 5 caracteres.</span> }
          </label>
        }
        <div class="modal-actions">
          <button type="button" class="btn btn-ghost" (click)="cancelar()">Cancelar</button>
          <button type="button" class="btn" [class.btn-danger]="e.peligro" [class.btn-primary]="!e.peligro" (click)="aceptar(e.pedirMotivo ?? false)">
            {{ e.confirmar ?? 'Confirmar' }}
          </button>
        </div>
      </app-modal>
    }`
})
export class ConfirmHostComponent {
  protected readonly svc = inject(ConfirmService);
  protected readonly motivo = signal('');
  protected readonly tocado = signal(false);

  protected cancelar() { this.reset(); this.svc.cerrar(false); }

  protected aceptar(pideMotivo: boolean) {
    this.tocado.set(true);
    if (pideMotivo && this.motivo().trim().length < 5) return;
    const m = this.motivo().trim();
    this.reset();
    this.svc.cerrar(true, m);
  }

  private reset() { this.motivo.set(''); this.tocado.set(false); }
}
