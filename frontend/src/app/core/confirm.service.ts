import { Injectable, signal } from '@angular/core';

export interface ConfirmOpciones {
  titulo: string;
  mensaje: string;
  confirmar?: string;
  peligro?: boolean;
  /** Si se indica, se pide un texto obligatorio (ej. motivo de anulación). */
  pedirMotivo?: boolean;
  etiquetaMotivo?: string;
}
export interface ConfirmEstado extends ConfirmOpciones { resolver: (r: { ok: boolean; motivo: string }) => void; }

@Injectable({ providedIn: 'root' })
export class ConfirmService {
  readonly estado = signal<ConfirmEstado | null>(null);

  pedir(o: ConfirmOpciones): Promise<{ ok: boolean; motivo: string }> {
    return new Promise(resolver => this.estado.set({ ...o, resolver }));
  }

  cerrar(ok: boolean, motivo = '') {
    const e = this.estado();
    this.estado.set(null);
    e?.resolver({ ok, motivo });
  }
}
