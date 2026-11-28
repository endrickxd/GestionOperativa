using GestionOperativa.Domain.Common;

namespace GestionOperativa.Domain.Entities;

public class Factura : BaseEntity
{
    private readonly List<DetalleFactura> _detalles = new();

    public string Numero { get; private set; } = string.Empty;
    public int ClienteId { get; private set; }
    public Cliente? Cliente { get; private set; }
    public int UsuarioId { get; private set; }
    public decimal PorcentajeIva { get; private set; }
    public bool Anulada { get; private set; }

    public IReadOnlyCollection<DetalleFactura> Detalles => _detalles.AsReadOnly();
    public decimal Subtotal => _detalles.Sum(d => d.Subtotal);
    public decimal Iva => Math.Round(Subtotal * PorcentajeIva / 100m, 2);
    public decimal Total => Subtotal + Iva;

    private Factura() { }

    public Factura(string numero, int clienteId, int usuarioId, decimal porcentajeIva)
    {
        Numero = numero;
        ClienteId = clienteId;
        UsuarioId = usuarioId;
        PorcentajeIva = porcentajeIva;
    }

    public void AgregarDetalle(Producto producto, int cantidad)
    {
        producto.DisminuirStock(cantidad); // la regla de stock vive en el dominio
        _detalles.Add(new DetalleFactura(producto.Id, producto.Nombre, cantidad, producto.PrecioVenta));
    }

    public void Anular() => Anulada = true;
}