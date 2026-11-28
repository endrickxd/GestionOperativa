using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionOperativa.Infrastructure.Persistence.Configurations;

public class FacturaConfiguration : IEntityTypeConfiguration<Factura>
{
    public void Configure(EntityTypeBuilder<Factura> builder)
    {
        builder.ToTable("Facturas");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Numero).IsRequired().HasMaxLength(20);
        builder.Property(f => f.PorcentajeIva).HasPrecision(5, 2);
        builder.HasIndex(f => f.Numero).IsUnique();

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