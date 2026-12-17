using GestionOperativa.Domain.Common;
using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Domain.Entities;

public class Producto : BaseEntity
{
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public TipoItem Tipo { get; private set; } = TipoItem.Producto;
    public string Unidad { get; private set; } = "unidad";
    public decimal PrecioVenta { get; private set; }
    public int StockActual { get; private set; }
    public int StockMinimo { get; private set; }
    public bool Activo { get; private set; } = true;

    private Producto() { }

    public Producto(string codigo, string nombre, TipoItem tipo, string unidad,
                    decimal precioVenta, int stockMinimo, string? descripcion = null)
    {
        ValidarValores(precioVenta, stockMinimo);

        Codigo = codigo.Trim().ToUpperInvariant();
        Nombre = nombre.Trim();
        Tipo = tipo;
        Unidad = LimpiarUnidad(unidad);
        PrecioVenta = precioVenta;
        StockMinimo = stockMinimo;
        Descripcion = LimpiarTexto(descripcion);
    }

    /// <summary>Propiedad calculada: no es una columna de la base de datos.</summary>
    public bool BajoMinimo => StockActual <= StockMinimo;

    public void AumentarStock(int cantidad)
    {
        if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor a cero.");
        StockActual += cantidad;
    }

    public void DisminuirStock(int cantidad)
    {
        if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor a cero.");
        if (cantidad > StockActual)
            throw new DomainException($"Stock insuficiente de '{Nombre}'. Disponible: {StockActual}.");
        StockActual -= cantidad;
    }

    public void AjustarStock(int nuevoStock)
    {
        if (nuevoStock < 0) throw new ArgumentException("El stock no puede ser negativo.");
        StockActual = nuevoStock;
    }

    public void Actualizar(string nombre, TipoItem tipo, string unidad,
                           decimal precioVenta, int stockMinimo, string? descripcion)
    {
        ValidarValores(precioVenta, stockMinimo);

        Nombre = nombre.Trim();
        Tipo = tipo;
        Unidad = LimpiarUnidad(unidad);
        PrecioVenta = precioVenta;
        StockMinimo = stockMinimo;
        Descripcion = LimpiarTexto(descripcion);
    }

    public void Desactivar() => Activo = false;

    private static void ValidarValores(decimal precioVenta, int stockMinimo)
    {
        if (precioVenta < 0) throw new ArgumentException("El precio no puede ser negativo.");
        if (stockMinimo < 0) throw new ArgumentException("El stock mínimo no puede ser negativo.");
    }

    private static string LimpiarUnidad(string unidad)
        => string.IsNullOrWhiteSpace(unidad) ? "unidad" : unidad.Trim();

    private static string? LimpiarTexto(string? texto)
        => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
