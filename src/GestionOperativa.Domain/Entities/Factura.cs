using GestionOperativa.Domain.Common;
using GestionOperativa.Domain.Enums;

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
    public string? MotivoAnulacion { get; private set; }

    public IReadOnlyCollection<DetalleFactura> Detalles => _detalles.AsReadOnly();

    // Totales calculados: no son columnas de la base de datos
    public decimal Subtotal => _detalles.Sum(d => d.Subtotal);
    public decimal Iva => CalcularIva(Subtotal, PorcentajeIva);
    public decimal Total => Subtotal + Iva;

    private Factura() { }

    public Factura(string numero, int clienteId, int usuarioId, decimal porcentajeIva)
    {
        Numero = numero;
        ClienteId = clienteId;
        UsuarioId = usuarioId;
        PorcentajeIva = porcentajeIva;
    }

    /// <summary>Misma fórmula para facturas, reportes y PDF.</summary>
    public static decimal CalcularIva(decimal subtotal, decimal porcentajeIva)
        => Math.Round(subtotal * porcentajeIva / 100m, 2, MidpointRounding.AwayFromZero);

    public void AgregarDetalle(Producto producto, int cantidad)
    {
        if (producto.Tipo != TipoItem.Producto)
            throw new DomainException($"'{producto.Nombre}' es un insumo y no se puede facturar.");

        producto.DisminuirStock(cantidad); // la regla de stock vive en el dominio
        _detalles.Add(new DetalleFactura(producto.Id, producto.Nombre, cantidad, producto.PrecioVenta));
    }

    public void Anular(string motivo)
    {
        if (Anulada) throw new DomainException("La factura ya está anulada.");
        Anulada = true;
        MotivoAnulacion = motivo.Trim();
    }
}
