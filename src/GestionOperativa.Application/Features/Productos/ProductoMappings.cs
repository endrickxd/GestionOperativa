using GestionOperativa.Domain.Entities;

namespace GestionOperativa.Application.Features.Productos;

public static class ProductoMappings
{
    public static ProductoDto ToDto(this Producto p) => new(
        p.Id, p.Codigo, p.Nombre, p.Descripcion,
        p.PrecioVenta, p.StockActual, p.StockMinimo, p.BajoMinimo, p.Activo);
}