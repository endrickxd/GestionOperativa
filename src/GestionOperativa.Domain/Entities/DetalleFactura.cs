using GestionOperativa.Domain.Common;

namespace GestionOperativa.Domain.Entities;

public class DetalleFactura : BaseEntity
{
    public int ProductoId { get; private set; }
    public string NombreProducto { get; private set; } = string.Empty;
    public int Cantidad { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public decimal Subtotal => Cantidad * PrecioUnitario;

    private DetalleFactura() { }

    public DetalleFactura(int productoId, string nombre, int cantidad, decimal precio)
    {
        ProductoId = productoId;
        NombreProducto = nombre;
        Cantidad = cantidad;
        PrecioUnitario = precio;
    }
}
