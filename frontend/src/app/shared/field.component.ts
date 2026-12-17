import { Component, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { mensajeControl } from '../core/api-error';

/** Etiqueta + campo + mensaje de error. El input va dentro como contenido. */
@Component({
  selector: 'app-field',
  // Default change detection: el estado del control cambia sin signals
  template: `
    <label class="field" [class.invalid]="error()">
      <span class="field-label">{{ label() }}@if (required()) {<b class="req">*</b>}</span>
      <ng-content />
      @if (error(); as e) { <span class="field-error">{{ e }}</span> }
      @else if (hint()) { <span class="field-hint">{{ hint() }}</span> }
    </label>`
})
export class FieldComponent {
  readonly label = input.required<string>();
  readonly control = input<AbstractControl | null>(null);
  readonly hint = input<string>('');
  readonly required = input(false);
  protected error() { return mensajeControl(this.control()); }
}
