export type Rol = 'Administrador' | 'Operador' | 'Auditor';
export type TipoItem = 'Producto' | 'Insumo';
export type TipoMovimiento = 'Entrada' | 'Salida' | 'Ajuste';

export interface Paged<T> {
  items: T[];
  total: number;
  pagina: number;
  tamanoPagina: number;
  totalPaginas: number;
}

export interface LoginResponse { token: string; expiraEn: string; nombre: string; email: string; rol: Rol; }
export interface Sesion { token: string; expiraEn: string; nombre: string; email: string; rol: Rol; }

export interface Producto {
  id: number; codigo: string; nombre: string; descripcion: string | null; tipo: TipoItem; unidad: string;
  precioVenta: number; stockActual: number; stockMinimo: number; bajoMinimo: boolean; activo: boolean;
}
export interface ProductoForm {
  codigo: string; nombre: string; descripcion: string | null; tipo: TipoItem; unidad: string;
  precioVenta: number; stockMinimo: number;
}

export interface Cliente { id: number; nombre: string; identificacion: string; email: string | null; telefono: string | null; }
export interface ClienteForm { nombre: string; identificacion: string; email: string | null; telefono: string | null; }

export interface Movimiento {
  id: number; productoId: number; codigoProducto: string; nombreProducto: string; tipo: TipoMovimiento;
  cantidad: number; stockResultante: number; motivo: string | null; usuario: string; fecha: string;
}
export interface AlertaStock {
  productoId: number; codigo: string; nombre: string; stockActual: number; stockMinimo: number; faltante: number; agotado: boolean;
}

export interface DetalleFactura { productoId: number; nombreProducto: string; cantidad: number; precioUnitario: number; subtotal: number; }
export interface Factura {
  id: number; numero: string; fecha: string; clienteId: number; clienteNombre: string; clienteIdentificacion: string;
  vendedor: string; porcentajeIva: number; subtotal: number; iva: number; total: number;
  anulada: boolean; motivoAnulacion: string | null; detalles: DetalleFactura[];
}
export interface FacturaResumen {
  id: number; numero: string; fecha: string; cliente: string; subtotal: number; iva: number; total: number; anulada: boolean;
}

export interface Usuario { id: number; nombreCompleto: string; email: string; rol: Rol; activo: boolean; creadoEn: string; }

export interface VentaDiaria { fecha: string; facturas: number; total: number; }
export interface TopProducto { nombre: string; cantidad: number; monto: number; }
export interface Dashboard {
  ventasHoy: number; facturasHoy: number; ventasMes: number; facturasMes: number;
  productosActivos: number; productosEnAlerta: number; valorInventario: number;
  ventasDiarias: VentaDiaria[]; topProductos: TopProducto[]; ultimasFacturas: FacturaResumen[];
}
export interface VentasFila { fecha: string; facturas: number; subtotal: number; iva: number; total: number; }
export interface VentasReporte {
  desde: string; hasta: string; filas: VentasFila[]; totalFacturas: number; totalSubtotal: number; totalIva: number; total: number;
}
export interface StockItem {
  productoId: number; codigo: string; nombre: string; tipo: string; unidad: string; stockActual: number; precioVenta: number; valor: number;
}
export interface StockValorizado { items: StockItem[]; valorTotal: number; unidadesTotal: number; }
