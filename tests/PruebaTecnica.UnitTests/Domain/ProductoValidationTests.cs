using PruebaTecnica.Domain.Entities;
using PruebaTecnica.Domain.Exceptions;

namespace PruebaTecnica.UnitTests.Domain;

public sealed class ProductoValidationTests
{
    [Fact]
    public void Crear_ConDescripcionMayorA500_LanzaDomainException()
    {
        // Arrange
        const string nombre = "Monitor";
        var descripcion = new string('a', 501);
        const decimal precio = 100m;
        const int stock = 1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, descripcion, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("La descripción no puede superar 500 caracteres", domainException.Message);
    }

    [Fact]
    public void Crear_ConDescripcionDe500Caracteres_EsValido()
    {
        // Arrange
        const string nombre = "Monitor";
        var descripcion = new string('a', 500);
        const decimal precio = 100m;
        const int stock = 1;

        // Act
        var producto = Producto.Crear(nombre, descripcion, precio, stock);

        // Assert
        Assert.Equal(descripcion, producto.Descripcion);
    }

    [Fact]
    public void Crear_ConPrecioDeTresDecimales_LanzaDomainException()
    {
        // Arrange
        const string nombre = "Monitor";
        const decimal precio = 1.234m;
        const int stock = 1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, null, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El precio no puede tener más de 2 decimales", domainException.Message);
    }

    [Fact]
    public void Crear_ConPrecioFueraDelRangoDeDecimal18_2_LanzaDomainException()
    {
        // Arrange
        const string nombre = "Monitor";
        const decimal precio = 10000000000000000m;
        const int stock = 1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, null, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El precio está fuera del rango permitido", domainException.Message);
    }

    [Fact]
    public void Crear_ConPrecioMaximoDeDecimal18_2_EsValido()
    {
        // Arrange
        const string nombre = "Monitor";
        const decimal precio = 9999999999999999.99m;
        const int stock = 1;

        // Act
        var producto = Producto.Crear(nombre, null, precio, stock);

        // Assert
        Assert.Equal(precio, producto.Precio);
    }
}
