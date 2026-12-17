using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionOperativa.Infrastructure.Persistence.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.NombreCompleto).IsRequired().HasMaxLength(150);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(150);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Rol).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(u => u.Email).IsUnique();
    }
}

public class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("Productos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Codigo).IsRequired().HasMaxLength(30);
        builder.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Descripcion).HasMaxLength(500);
        builder.Property(p => p.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Unidad).IsRequired().HasMaxLength(20);
        builder.Property(p => p.PrecioVenta).HasPrecision(18, 2);

        builder.HasIndex(p => p.Codigo).IsUnique();
        builder.HasIndex(p => p.Nombre);

        builder.Ignore(p => p.BajoMinimo); // propiedad calculada, no es columna

        // Control de concurrencia: si dos usuarios modifican el stock a la vez, el segundo recibe un error
        builder.Property<byte[]>("RowVersion").IsRowVersion();
    }
}

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Nombre).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Identificacion).IsRequired().HasMaxLength(20);
        builder.Property(c => c.Email).HasMaxLength(150);
        builder.Property(c => c.Telefono).HasMaxLength(20);

        builder.HasIndex(c => c.Identificacion).IsUnique();
    }
}

public class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
    {
        builder.ToTable("MovimientosInventario");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Motivo).HasMaxLength(300);

        builder.HasOne(m => m.Producto)
               .WithMany()
               .HasForeignKey(m => m.ProductoId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
               .WithMany()
               .HasForeignKey(m => m.UsuarioId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => m.CreadoEn);
    }
}

public class FacturaConfiguration : IEntityTypeConfiguration<Factura>
{
    public void Configure(EntityTypeBuilder<Factura> builder)
    {
        builder.ToTable("Facturas");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Numero).IsRequired().HasMaxLength(20);
        builder.Property(f => f.PorcentajeIva).HasPrecision(5, 2);
        builder.Property(f => f.MotivoAnulacion).HasMaxLength(200);
        builder.HasIndex(f => f.Numero).IsUnique();
        builder.HasIndex(f => f.CreadoEn);

        // Totales calculados: no son columnas
        builder.Ignore(f => f.Subtotal);
        builder.Ignore(f => f.Iva);
        builder.Ignore(f => f.Total);

        builder.HasOne(f => f.Cliente)
               .WithMany()
               .HasForeignKey(f => f.ClienteId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
               .WithMany()
               .HasForeignKey(f => f.UsuarioId)
               .OnDelete(DeleteBehavior.Restrict);

        // La colección pública es de solo lectura; EF usa el campo privado _detalles
        builder.HasMany(f => f.Detalles)
               .WithOne()
               .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(f => f.Detalles).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class DetalleFacturaConfiguration : IEntityTypeConfiguration<DetalleFactura>
{
    public void Configure(EntityTypeBuilder<DetalleFactura> builder)
    {
        builder.ToTable("DetallesFactura");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.NombreProducto).IsRequired().HasMaxLength(150);
        builder.Property(d => d.PrecioUnitario).HasPrecision(18, 2);
        builder.Ignore(d => d.Subtotal);

        builder.HasOne<Producto>()
               .WithMany()
               .HasForeignKey(d => d.ProductoId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
