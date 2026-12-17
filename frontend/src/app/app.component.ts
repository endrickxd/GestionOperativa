import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ToastHostComponent } from './shared/toast-host.component';
import { ConfirmHostComponent } from './shared/confirm-host.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, ToastHostComponent, ConfirmHostComponent],
  template: `<router-outlet /><app-toast-host /><app-confirm-host />`
})
export class AppComponent {
  constructor() {
    const guardado = localStorage.getItem('go.tema');
    const oscuro = guardado ? guardado === 'oscuro' : window.matchMedia('(prefers-color-scheme: dark)').matches;
    document.documentElement.dataset['tema'] = oscuro ? 'oscuro' : 'claro';
  }
}
