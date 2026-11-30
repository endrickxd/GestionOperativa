using GestionOperativa.Domain.Common;

namespace GestionOperativa.Domain.Entities;

public class Producto : BaseEntity
{
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public decimal PrecioVenta { get; private set; }
    public int StockActual { get; private set; }
    public int StockMinimo { get; private set; }
    public bool Activo { get; private set; } = true;

    private Producto() { }

    public Producto(string codigo, string nombre, decimal precioVenta, int stockMinimo, string? descripcion = null)
    {
        if (precioVenta < 0) throw new ArgumentException("El precio no puede ser negativo.");
        if (stockMinimo < 0) throw new ArgumentException("El stock mínimo no puede ser negativo.");

        Codigo = codigo.Trim().ToUpperInvariant();
        Nombre = nombre.Trim();
        PrecioVenta = precioVenta;
        StockMinimo = stockMinimo;
        Descripcion = descripcion;
    }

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
            throw new InvalidOperationException($"Stock insuficiente de '{Nombre}'. Disponible: {StockActual}.");
        StockActual -= cantidad;

    }
    public void AjustarStock(int nuevoStock)
    {
        if (nuevoStock < 0) throw new ArgumentException("El stock no puede ser negativo.");
        StockActual = nuevoStock;
    }

    public void Desactivar() => Activo = false;
    public void Actualizar(string nombre, decimal precio, int stockMinimo, string? descripcion)
    {
        Nombre = nombre.Trim();
        PrecioVenta = precio;
        StockMinimo = stockMinimo;
        Descripcion = descripcion;
    }
}