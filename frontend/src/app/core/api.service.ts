import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { environment } from '../../environments/environment';
import {
  AlertaStock, Cliente, ClienteForm, Dashboard, Factura, FacturaResumen, Movimiento, Paged, Producto,
  ProductoForm, Rol, StockValorizado, TopProducto, Usuario, VentasReporte
} from './models';

type Filtro = Record<string, string | number | boolean | null | undefined>;

function params(f: Filtro = {}): HttpParams {
  let p = new HttpParams();
  for (const [k, v] of Object.entries(f)) {
    if (v !== null && v !== undefined && v !== '' && v !== false) p = p.set(k, String(v));
  }
  return p;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // ----- Auth -----
  cambiarPassword(passwordActual: string, passwordNueva: string) {
    return this.http.post<void>(`${this.base}/auth/cambiar-password`, { passwordActual, passwordNueva });
  }

  // ----- Productos -----
  productos(f: Filtro) { return this.http.get<Paged<Producto>>(`${this.base}/productos`, { params: params(f) }); }
  crearProducto(d: ProductoForm) { return this.http.post<Producto>(`${this.base}/productos`, d); }
  actualizarProducto(id: number, d: Omit<ProductoForm, 'codigo'>) { return this.http.put<Producto>(`${this.base}/productos/${id}`, d); }
  desactivarProducto(id: number) { return this.http.delete<void>(`${this.base}/productos/${id}`); }

  // ----- Clientes -----
  clientes(f: Filtro) { return this.http.get<Paged<Cliente>>(`${this.base}/clientes`, { params: params(f) }); }
  crearCliente(d: ClienteForm) { return this.http.post<Cliente>(`${this.base}/clientes`, d); }
  actualizarCliente(id: number, d: Omit<ClienteForm, 'identificacion'>) { return this.http.put<Cliente>(`${this.base}/clientes/${id}`, d); }
  desactivarCliente(id: number) { return this.http.delete<void>(`${this.base}/clientes/${id}`); }

  // ----- Inventario -----
  entrada(productoId: number, cantidad: number, motivo: string | null) {
    return this.http.post<Movimiento>(`${this.base}/inventario/entrada`, { productoId, cantidad, motivo });
  }
  salida(productoId: number, cantidad: number, motivo: string | null) {
    return this.http.post<Movimiento>(`${this.base}/inventario/salida`, { productoId, cantidad, motivo });
  }
  ajuste(productoId: number, nuevoStock: number, motivo: string) {
    return this.http.post<Movimiento>(`${this.base}/inventario/ajuste`, { productoId, nuevoStock, motivo });
  }
  movimientos(f: Filtro) { return this.http.get<Paged<Movimiento>>(`${this.base}/inventario/movimientos`, { params: params(f) }); }
  movimientosCsv(f: Filtro) {
    return this.http.get(`${this.base}/inventario/movimientos/csv`, { params: params(f), observe: 'response', responseType: 'blob' });
  }
  alertas() { return this.http.get<AlertaStock[]>(`${this.base}/inventario/alertas`); }

  // ----- Facturas -----
  configuracionFacturas() { return this.http.get<{ porcentajeIva: number }>(`${this.base}/facturas/configuracion`); }
  facturas(f: Filtro) { return this.http.get<Paged<FacturaResumen>>(`${this.base}/facturas`, { params: params(f) }); }
  factura(id: number) { return this.http.get<Factura>(`${this.base}/facturas/${id}`); }
  crearFactura(clienteId: number, lineas: { productoId: number; cantidad: number }[]) {
    return this.http.post<Factura>(`${this.base}/facturas`, { clienteId, lineas });
  }
  anularFactura(id: number, motivo: string) { return this.http.post<void>(`${this.base}/facturas/${id}/anular`, { motivo }); }
  facturaPdf(id: number) {
    return this.http.get(`${this.base}/facturas/${id}/pdf`, { observe: 'response', responseType: 'blob' });
  }

  // ----- Reportes -----
  dashboard() { return this.http.get<Dashboard>(`${this.base}/reportes/dashboard`); }
  ventas(f: Filtro) { return this.http.get<VentasReporte>(`${this.base}/reportes/ventas`, { params: params(f) }); }
  ventasCsv(f: Filtro) {
    return this.http.get(`${this.base}/reportes/ventas/csv`, { params: params(f), observe: 'response', responseType: 'blob' });
  }
  stockValorizado() { return this.http.get<StockValorizado>(`${this.base}/reportes/stock-valorizado`); }
  stockCsv() {
    return this.http.get(`${this.base}/reportes/stock-valorizado/csv`, { observe: 'response', responseType: 'blob' });
  }
  topProductos(f: Filtro) { return this.http.get<TopProducto[]>(`${this.base}/reportes/top-productos`, { params: params(f) }); }

  // ----- Usuarios -----
  usuarios() { return this.http.get<Usuario[]>(`${this.base}/usuarios`); }
  crearUsuario(d: { nombreCompleto: string; email: string; password: string; rol: Rol }) {
    return this.http.post<Usuario>(`${this.base}/usuarios`, d);
  }
  actualizarUsuario(id: number, d: { nombreCompleto: string; rol: Rol }) { return this.http.put<Usuario>(`${this.base}/usuarios/${id}`, d); }
  estadoUsuario(id: number, activo: boolean) { return this.http.put<void>(`${this.base}/usuarios/${id}/estado`, { activo }); }
  passwordUsuario(id: number, passwordNueva: string) { return this.http.put<void>(`${this.base}/usuarios/${id}/password`, { passwordNueva }); }

  /** Guarda un archivo recibido como blob usando el nombre sugerido por el servidor. */
  descargar(resp: HttpResponse<Blob>, nombrePorDefecto: string): void {
    const cd = resp.headers.get('Content-Disposition') ?? '';
    const m = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(cd);
    const nombre = m ? decodeURIComponent(m[1]) : nombrePorDefecto;
    this.guardarBlob(resp.body as Blob, nombre);
  }

  abrirPdf(resp: HttpResponse<Blob>): void {
    const url = URL.createObjectURL(resp.body as Blob);
    window.open(url, '_blank');
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  }

  private guardarBlob(blob: Blob, nombre: string) {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = nombre;
    a.click();
    URL.revokeObjectURL(url);
  }
}
