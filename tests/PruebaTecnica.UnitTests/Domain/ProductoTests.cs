using PruebaTecnica.Domain.Entities;
using PruebaTecnica.Domain.Exceptions;

namespace PruebaTecnica.UnitTests.Domain;

public sealed class ProductoTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConNombreVacio_LanzaDomainException(string nombre)
    {
        // Arrange
        const decimal precio = 100m;
        const int stock = 1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, null, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El nombre es obligatorio", domainException.Message);
    }

    [Fact]
    public void Crear_ConNombreMayorA100_LanzaDomainException()
    {
        // Arrange
        var nombre = new string('a', 101);
        const decimal precio = 100m;
        const int stock = 1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, null, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El nombre no puede superar 100 caracteres", domainException.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Crear_ConPrecioNoPositivo_LanzaDomainException(decimal precio)
    {
        // Arrange
        const string nombre = "Monitor";
        const int stock = 1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, null, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El precio debe ser mayor que 0", domainException.Message);
    }

    [Fact]
    public void Crear_ConStockNegativo_LanzaDomainException()
    {
        // Arrange
        const string nombre = "Monitor";
        const decimal precio = 100m;
        const int stock = -1;

        // Act
        var ex = Record.Exception(() => Producto.Crear(nombre, null, precio, stock));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El stock no puede ser negativo", domainException.Message);
    }

    [Fact]
    public void Crear_ConNombreDe100Caracteres_EsValido()
    {
        // Arrange
        var nombre = new string('a', 100);
        const decimal precio = 100m;
        const int stock = 1;

        // Act
        var producto = Producto.Crear(nombre, null, precio, stock);

        // Assert
        Assert.Equal(nombre, producto.Nombre);
    }

    [Fact]
    public void Crear_ProductoValido_EsActivoYGeneraFechaUtc()
    {
        // Arrange
        var antes = DateTime.UtcNow.AddSeconds(-1);
        const string nombre = "Monitor";
        const string descripcion = "Monitor 27 pulgadas";
        const decimal precio = 950000m;
        const int stock = 8;

        // Act
        var producto = Producto.Crear(nombre, descripcion, precio, stock);

        // Assert
        var despues = DateTime.UtcNow.AddSeconds(1);
        Assert.True(producto.Activo);
        Assert.InRange(producto.FechaCreacion, antes, despues);
        Assert.Equal(DateTimeKind.Utc, producto.FechaCreacion.Kind);
        Assert.Equal(0, producto.Id);
        Assert.Equal(nombre, producto.Nombre);
        Assert.Equal(descripcion, producto.Descripcion);
        Assert.Equal(precio, producto.Precio);
        Assert.Equal(stock, producto.Stock);
    }

    [Fact]
    public void Crear_RecortaEspaciosYConvierteDescripcionVaciaEnNull()
    {
        // Arrange
        const string nombreConEspacios = "  Monitor  ";
        const string descripcionVacia = "   ";
        const decimal precio = 100m;
        const int stock = 1;

        // Act
        var producto = Producto.Crear(nombreConEspacios, descripcionVacia, precio, stock);

        // Assert
        Assert.Equal("Monitor", producto.Nombre);
        Assert.Null(producto.Descripcion);
    }

    [Fact]
    public void Actualizar_ConDatosValidos_ActualizaCampos()
    {
        // Arrange
        var producto = Producto.Crear("Monitor", null, 100m, 1);
        const string nuevoNombre = "Monitor Samsung 27";
        const string nuevaDescripcion = "Monitor de 27 pulgadas";
        const decimal nuevoPrecio = 1000000m;
        const int nuevoStock = 12;

        // Act
        producto.Actualizar(nuevoNombre, nuevaDescripcion, nuevoPrecio, nuevoStock);

        // Assert
        Assert.Equal(nuevoNombre, producto.Nombre);
        Assert.Equal(nuevaDescripcion, producto.Descripcion);
        Assert.Equal(nuevoPrecio, producto.Precio);
        Assert.Equal(nuevoStock, producto.Stock);
    }

    [Fact]
    public void Actualizar_ConDatosInvalidos_LanzaYNoModifica()
    {
        // Arrange
        var producto = Producto.Crear("Monitor", null, 100m, 1);

        // Act
        var ex = Record.Exception(() => producto.Actualizar("", null, 200m, 5));

        // Assert
        var domainException = Assert.IsType<DomainException>(ex);
        Assert.Equal("El nombre es obligatorio", domainException.Message);
        Assert.Equal("Monitor", producto.Nombre);
        Assert.Equal(100m, producto.Precio);
        Assert.Equal(1, producto.Stock);
    }

    [Fact]
    public void Desactivar_CambiaActivoAFalse()
    {
        // Arrange
        var producto = Producto.Crear("Monitor", null, 100m, 1);

        // Act
        producto.Desactivar();

        // Assert
        Assert.False(producto.Activo);
    }
}
