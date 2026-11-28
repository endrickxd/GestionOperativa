using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionOperativa.Infrastructure.Persistence.Configurations;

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