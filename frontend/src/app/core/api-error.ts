import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormGroup } from '@angular/forms';

export interface ErrorApi { mensaje: string; campos: Record<string, string[]>; }

/** Convierte la respuesta ProblemDetails de la API en un mensaje legible. */
export function leerError(err: unknown): ErrorApi {
  const e = err as HttpErrorResponse;
  const body = e?.error;
  if (body && typeof body === 'object') {
    if (body.errors && typeof body.errors === 'object') {
      const campos: Record<string, string[]> = {};
      for (const [k, v] of Object.entries(body.errors as Record<string, string[]>)) {
        campos[k.charAt(0).toLowerCase() + k.slice(1)] = v;
      }
      const primero = Object.values(campos)[0]?.[0] ?? 'Revisa los datos ingresados.';
      return { mensaje: primero, campos };
    }
    if (body.detail) return { mensaje: String(body.detail), campos: {} };
    if (body.title) return { mensaje: String(body.title), campos: {} };
  }
  if (e?.status === 0) return { mensaje: 'No se pudo conectar con el servidor.', campos: {} };
  if (e?.status === 403) return { mensaje: 'No tienes permiso para realizar esta acción.', campos: {} };
  if (e?.status === 429) return { mensaje: 'Demasiados intentos. Espera un minuto.', campos: {} };
  return { mensaje: 'Ocurrió un error inesperado.', campos: {} };
}

/** Pinta en el formulario los errores de validación que devolvió el servidor. */
export function aplicarErroresServidor(form: FormGroup, campos: Record<string, string[]>) {
  for (const [nombre, msgs] of Object.entries(campos)) {
    const c: AbstractControl | null = form.get(nombre);
    if (c) c.setErrors({ servidor: msgs[0] });
  }
}

/** Mensaje de error de un control para mostrar bajo el campo. */
export function mensajeControl(c: AbstractControl | null): string | null {
  if (!c || !c.errors || !(c.touched || c.dirty)) return null;
  const e = c.errors;
  if (e['servidor']) return e['servidor'];
  if (e['required']) return 'Este campo es obligatorio.';
  if (e['email']) return 'Ingresa un correo válido.';
  if (e['minlength']) return `Mínimo ${e['minlength'].requiredLength} caracteres.`;
  if (e['maxlength']) return `Máximo ${e['maxlength'].requiredLength} caracteres.`;
  if (e['min']) return `El valor mínimo es ${e['min'].min}.`;
  if (e['max']) return `El valor máximo es ${e['max'].max}.`;
  if (e['pattern']) return e['patronMsg'] ?? 'El formato no es válido.';
  if (e['coincide']) return 'Las contraseñas no coinciden.';
  if (e['password']) return e['password'];
  return 'Valor no válido.';
}
