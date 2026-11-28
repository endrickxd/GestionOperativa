using GestionOperativa.Domain.Common;
using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Domain.Entities;

public class MovimientoInventario : BaseEntity
{
    public int ProductoId { get; private set; }
    public Producto? Producto { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public int Cantidad { get; private set; }
    public int StockResultante { get; private set; }
    public string? Motivo { get; private set; }
    public int UsuarioId { get; private set; }

    private MovimientoInventario() { }

    public MovimientoInventario(int productoId, TipoMovimiento tipo, int cantidad,
                                int stockResultante, int usuarioId, string? motivo = null)
    {
        ProductoId = productoId;
        Tipo = tipo;
        Cantidad = cantidad;
        StockResultante = stockResultante;
        UsuarioId = usuarioId;
        Motivo = motivo;
    }
}