namespace GestionOperativa.Application.Features.Productos;

public record ProductoDto(
    int Id, string Codigo, string Nombre, string? Descripcion,
    decimal PrecioVenta, int StockActual, int StockMinimo, bool BajoMinimo, bool Activo);

public record CrearProductoRequest(
    string Codigo, string Nombre, string? Descripcion, decimal PrecioVenta, int StockMinimo);

public record ActualizarProductoRequest(
    string Nombre, string? Descripcion, decimal PrecioVenta, int StockMinimo);

public record ProductoFiltro(
    string? Buscar = null, bool SoloBajoMinimo = false, int Pagina = 1, int TamanoPagina = 10);