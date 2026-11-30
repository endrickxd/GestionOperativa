using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Application.Features.Inventario;

// Para entradas y salidas
public record MovimientoRequest(int ProductoId, int Cantidad, string? Motivo);

// Para ajustes: NuevoStock es el stock REAL contado, no la diferencia
public record AjusteRequest(int ProductoId, int NuevoStock, string Motivo);

public record MovimientoDto(
    int Id, int ProductoId, string CodigoProducto, string NombreProducto,
    string Tipo, int Cantidad, int StockResultante, string? Motivo,
    string Usuario, DateTime Fecha);

public record MovimientoFiltro(
    int? ProductoId = null, TipoMovimiento? Tipo = null,
    DateTime? Desde = null, DateTime? Hasta = null,
    int Pagina = 1, int TamanoPagina = 20);

public record AlertaStockDto(
    int ProductoId, string Codigo, string Nombre,
    int StockActual, int StockMinimo, int Faltante, bool Agotado);