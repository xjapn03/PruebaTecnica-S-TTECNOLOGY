using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using PruebaTecnica.Domain.Entities;
using PruebaTecnica.Infrastructure.Persistence;

namespace PruebaTecnica.UnitTests.Infrastructure;

public sealed class AppDbContextModelTests
{
    [Fact]
    public void Producto_maps_to_Productos_table()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entity = context.Model.FindEntityType(typeof(Producto));

        // Assert
        Assert.NotNull(entity);
        Assert.Equal("Productos", entity.GetTableName());
    }

    [Fact]
    public void Producto_has_identity_primary_key()
    {
        // Arrange
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(Producto));
        Assert.NotNull(entity);

        // Act
        var primaryKey = entity.FindPrimaryKey();

        // Assert
        Assert.NotNull(primaryKey);
        var property = Assert.Single(primaryKey.Properties);
        Assert.Equal(nameof(Producto.Id), property.Name);
        Assert.Equal(ValueGenerated.OnAdd, property.ValueGenerated);
    }

    [Theory]
    [InlineData(nameof(Producto.Nombre), "varchar(100)", false)]
    [InlineData(nameof(Producto.Descripcion), "varchar(500)", true)]
    [InlineData(nameof(Producto.Precio), "decimal(18,2)", false)]
    [InlineData(nameof(Producto.Stock), "int", false)]
    [InlineData(nameof(Producto.Activo), "bit", false)]
    [InlineData(nameof(Producto.FechaCreacion), "datetime", false)]
    public void Producto_properties_use_canonical_column_types(string propertyName, string columnType, bool nullable)
    {
        // Arrange
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(Producto));
        Assert.NotNull(entity);

        // Act
        var property = entity.FindProperty(propertyName);

        // Assert
        Assert.NotNull(property);
        Assert.Equal(columnType, property.GetColumnType());
        Assert.Equal(nullable, property.IsNullable);
    }

    private static AppDbContext CreateContext()
    {
        // The model is inspected only; no connection is opened.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(
                "Server=localhost;Database=PruebaTecnicaModel;Integrated Security=True;TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options);
    }
}
