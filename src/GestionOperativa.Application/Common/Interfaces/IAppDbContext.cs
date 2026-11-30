using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Usuario> Usuarios { get; }
    DbSet<Producto> Productos { get; }
    DbSet<MovimientoInventario> Movimientos { get; }
    DbSet<Cliente> Clientes { get; }
    DbSet<Factura> Facturas { get; }
    DbSet<DetalleFactura> DetallesFactura { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}