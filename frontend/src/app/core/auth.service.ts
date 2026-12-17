import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { LoginResponse, Rol, Sesion } from './models';

const CLAVE = 'go.sesion';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly _sesion = signal<Sesion | null>(this.leer());

  readonly sesion = this._sesion.asReadonly();
  readonly autenticado = computed(() => this._sesion() !== null);
  readonly rol = computed(() => this._sesion()?.rol ?? null);
  readonly token = computed(() => this._sesion()?.token ?? null);

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/auth/login`, { email, password }).pipe(
      tap(r => {
        this._sesion.set(r);
        sessionStorage.setItem(CLAVE, JSON.stringify(r));
      })
    );
  }

  logout(): void {
    this._sesion.set(null);
    sessionStorage.removeItem(CLAVE);
    this.router.navigate(['/login']);
  }

  tieneRol(...roles: Rol[]): boolean {
    const r = this.rol();
    return r !== null && roles.includes(r);
  }

  private leer(): Sesion | null {
    try {
      const raw = sessionStorage.getItem(CLAVE);
      if (!raw) return null;
      const s = JSON.parse(raw) as Sesion;
      return new Date(s.expiraEn).getTime() > Date.now() ? s : null;
    } catch {
      return null;
    }
  }
}
