using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.Infrastructure.Persistence.Configurations;

public sealed class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("Productos");

        builder.HasKey(producto => producto.Id);
        builder.Property(producto => producto.Id).ValueGeneratedOnAdd();

        builder.Property(producto => producto.Nombre)
            .HasColumnType("varchar(100)")
            .IsRequired();

        builder.Property(producto => producto.Descripcion)
            .HasColumnType("varchar(500)");

        builder.Property(producto => producto.Precio)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(producto => producto.Stock)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(producto => producto.Activo)
            .HasColumnType("bit")
            .IsRequired();

        builder.Property(producto => producto.FechaCreacion)
            .HasColumnType("datetime")
            .IsRequired();
    }
}
