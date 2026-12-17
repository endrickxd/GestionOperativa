import { Injectable, signal } from '@angular/core';

export interface Toast { id: number; tipo: 'ok' | 'error' | 'info'; texto: string; }

@Injectable({ providedIn: 'root' })
export class ToastService {
  private seq = 0;
  readonly toasts = signal<Toast[]>([]);

  ok(texto: string) { this.add('ok', texto); }
  error(texto: string) { this.add('error', texto, 6000); }
  info(texto: string) { this.add('info', texto); }

  cerrar(id: number) { this.toasts.update(l => l.filter(t => t.id !== id)); }

  private add(tipo: Toast['tipo'], texto: string, ms = 3500) {
    const id = ++this.seq;
    this.toasts.update(l => [...l, { id, tipo, texto }]);
    setTimeout(() => this.cerrar(id), ms);
  }
}
