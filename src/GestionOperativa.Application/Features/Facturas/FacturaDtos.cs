namespace GestionOperativa.Application.Features.Facturas;

public record LineaFacturaRequest(int ProductoId, int Cantidad);

public record CrearFacturaRequest(int ClienteId, List<LineaFacturaRequest> Lineas);

public record AnularFacturaRequest(string Motivo);

public record DetalleFacturaDto(
    int ProductoId, string NombreProducto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record FacturaDto(
    int Id, string Numero, DateTime Fecha,
    int ClienteId, string ClienteNombre, string ClienteIdentificacion,
    string Vendedor, decimal PorcentajeIva,
    decimal Subtotal, decimal Iva, decimal Total, bool Anulada,
    IReadOnlyList<DetalleFacturaDto> Detalles);

public record FacturaResumenDto(
    int Id, string Numero, DateTime Fecha, string Cliente,
    decimal Subtotal, decimal Iva, decimal Total, bool Anulada);

public record FacturaFiltro(
    string? Buscar = null, int? ClienteId = null,
    DateTime? Desde = null, DateTime? Hasta = null,
    bool? Anulada = null, int Pagina = 1, int TamanoPagina = 20);