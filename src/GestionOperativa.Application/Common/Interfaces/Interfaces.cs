using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Common.Interfaces;

/// <summary>Acceso a datos que necesita la aplicación. Lo implementa Infrastructure.</summary>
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

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiraEn) Generar(Usuario usuario);
}
