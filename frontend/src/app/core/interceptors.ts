import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ToastService } from './toast.service';

/** Agrega el token JWT a cada petición hacia la API. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).token();
  return next(token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req);
};

/** Si la sesión caduca o el usuario es desactivado (401), vuelve al login. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const toast = inject(ToastService);
  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401 && !req.url.endsWith('/auth/login') && auth.autenticado()) {
        auth.logout();
        toast.error('Tu sesión terminó. Inicia sesión nuevamente.');
      } else if (err.status === 0) {
        toast.error('No se pudo conectar con el servidor. ¿Está la API en ejecución?');
      }
      return throwError(() => err);
    })
  );
};
