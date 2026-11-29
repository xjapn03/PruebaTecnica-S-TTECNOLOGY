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
        var ex = Assert.Throws<DomainException>(() => Producto.Crear(nombre, null, 100m, 1));

        Assert.Equal("El nombre es obligatorio", ex.Message);
    }

    [Fact]
    public void Crear_ConNombreMayorA100_LanzaDomainException()
    {
        var nombre = new string('a', 101);

        var ex = Assert.Throws<DomainException>(() => Producto.Crear(nombre, null, 100m, 1));

        Assert.Equal("El nombre no puede superar 100 caracteres", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Crear_ConPrecioNoPositivo_LanzaDomainException(decimal precio)
    {
        var ex = Assert.Throws<DomainException>(() => Producto.Crear("Monitor", null, precio, 1));

        Assert.Equal("El precio debe ser mayor que 0", ex.Message);
    }

    [Fact]
    public void Crear_ConStockNegativo_LanzaDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => Producto.Crear("Monitor", null, 100m, -1));

        Assert.Equal("El stock no puede ser negativo", ex.Message);
    }

    [Fact]
    public void Crear_ConNombreDe100Caracteres_EsValido()
    {
        var nombre = new string('a', 100);

        var producto = Producto.Crear(nombre, null, 100m, 1);

        Assert.Equal(nombre, producto.Nombre);
    }

    [Fact]
    public void Crear_ProductoValido_EsActivoYGeneraFechaUtc()
    {
        var antes = DateTime.UtcNow.AddSeconds(-1);

        var producto = Producto.Crear("Monitor", "Monitor 27 pulgadas", 950000m, 8);

        var despues = DateTime.UtcNow.AddSeconds(1);

        Assert.True(producto.Activo);
        Assert.InRange(producto.FechaCreacion, antes, despues);
        Assert.Equal(DateTimeKind.Utc, producto.FechaCreacion.Kind);
        Assert.Equal(0, producto.Id);
        Assert.Equal("Monitor", producto.Nombre);
        Assert.Equal("Monitor 27 pulgadas", producto.Descripcion);
        Assert.Equal(950000m, producto.Precio);
        Assert.Equal(8, producto.Stock);
    }

    [Fact]
    public void Crear_RecortaEspaciosYConvierteDescripcionVaciaEnNull()
    {
        var producto = Producto.Crear("  Monitor  ", "   ", 100m, 1);

        Assert.Equal("Monitor", producto.Nombre);
        Assert.Null(producto.Descripcion);
    }

    [Fact]
    public void Actualizar_ConDatosValidos_ActualizaCampos()
    {
        var producto = Producto.Crear("Monitor", null, 100m, 1);

        producto.Actualizar("Monitor Samsung 27", "Monitor de 27 pulgadas", 1000000m, 12);

        Assert.Equal("Monitor Samsung 27", producto.Nombre);
        Assert.Equal("Monitor de 27 pulgadas", producto.Descripcion);
        Assert.Equal(1000000m, producto.Precio);
        Assert.Equal(12, producto.Stock);
    }

    [Fact]
    public void Actualizar_ConDatosInvalidos_LanzaYNoModifica()
    {
        var producto = Producto.Crear("Monitor", null, 100m, 1);

        Assert.Throws<DomainException>(() => producto.Actualizar("", null, 200m, 5));

        Assert.Equal("Monitor", producto.Nombre);
        Assert.Equal(100m, producto.Precio);
        Assert.Equal(1, producto.Stock);
    }

    [Fact]
    public void Desactivar_CambiaActivoAFalse()
    {
        var producto = Producto.Crear("Monitor", null, 100m, 1);

        producto.Desactivar();

        Assert.False(producto.Activo);
    }
}
