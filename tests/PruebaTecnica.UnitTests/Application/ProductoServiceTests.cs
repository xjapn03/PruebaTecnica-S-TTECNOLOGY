using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Exceptions;
using PruebaTecnica.Application.Services;
using PruebaTecnica.Application.Validators;
using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.UnitTests.Application;

public sealed class ProductoServiceTests
{
    [Fact]
    public async Task ListarAsync_DevuelveSoloActivosMapeados()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var activo = Producto.Crear("Monitor", "Monitor 27 pulgadas", 950000m, 8);
        var inactivo = Producto.Crear("Mouse", null, 85000m, 25);
        inactivo.Desactivar();
        repository.Seed(activo, inactivo);
        var service = CrearServicio(repository);

        // Act
        var result = await service.ListarAsync();

        // Assert
        var dto = Assert.Single(result);
        Assert.Equal("Monitor", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task ListarAsync_ConIncluirInactivos_DevuelveTambienInactivos()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var activo = Producto.Crear("Monitor", null, 950000m, 8);
        var inactivo = Producto.Crear("Mouse", null, 85000m, 25);
        inactivo.Desactivar();
        repository.Seed(activo, inactivo);
        var service = CrearServicio(repository);

        // Act
        var result = await service.ListarAsync(incluirInactivos: true);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, dto => dto.Nombre == "Monitor" && dto.Activo);
        Assert.Contains(result, dto => dto.Nombre == "Mouse" && !dto.Activo);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoExiste_DevuelveDto()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        repository.Seed(Producto.Crear("Monitor", null, 100m, 1));
        var service = CrearServicio(repository);

        // Act
        var result = await service.ObtenerPorIdAsync(0);

        // Assert
        Assert.Equal("Monitor", result.Nombre);
        Assert.Equal(100m, result.Precio);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoNoExiste_LanzaNotFoundException()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var service = CrearServicio(repository);

        // Act
        var ex = await Record.ExceptionAsync(async () => await service.ObtenerPorIdAsync(999));

        // Assert
        var notFound = Assert.IsType<NotFoundException>(ex);
        Assert.Equal("No existe un producto activo con id 999", notFound.Message);
    }

    [Fact]
    public async Task CrearAsync_ConRequestValido_AgregaYDevuelveDto()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var service = CrearServicio(repository);
        var request = new CrearProductoRequest("Monitor", "Monitor 27 pulgadas", 950000m, 8);

        // Act
        var result = await service.CrearAsync(request);

        // Assert
        Assert.Equal(1, repository.Agregados);
        Assert.Equal("Monitor", result.Nombre);
        Assert.Equal("Monitor 27 pulgadas", result.Descripcion);
        Assert.Equal(950000m, result.Precio);
        Assert.Equal(8, result.Stock);
        Assert.True(result.Activo);
        Assert.Equal(DateTimeKind.Utc, result.FechaCreacion.Kind);
    }

    [Fact]
    public async Task CrearAsync_ConRequestInvalido_LanzaRequestValidationExceptionConTodosLosErrores()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var service = CrearServicio(repository);
        var request = new CrearProductoRequest("", null, -500m, -10);

        // Act
        var ex = await Record.ExceptionAsync(async () => await service.CrearAsync(request));

        // Assert
        var validation = Assert.IsType<RequestValidationException>(ex);
        Assert.Equal(3, validation.Errors.Count);
        Assert.Contains("El nombre es obligatorio", validation.Errors);
        Assert.Contains("El precio debe ser mayor que 0", validation.Errors);
        Assert.Contains("El stock no puede ser negativo", validation.Errors);
        Assert.Equal(0, repository.Agregados);
    }

    [Fact]
    public async Task ActualizarAsync_CuandoNoExiste_LanzaNotFoundException()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var service = CrearServicio(repository);
        var request = new ActualizarProductoRequest("Monitor", null, 100m, 1);

        // Act
        var ex = await Record.ExceptionAsync(async () => await service.ActualizarAsync(999, request));

        // Assert
        var notFound = Assert.IsType<NotFoundException>(ex);
        Assert.Equal("No existe un producto activo con id 999", notFound.Message);
        Assert.Equal(0, repository.Actualizaciones);
    }

    [Fact]
    public async Task ActualizarAsync_ConRequestValido_ActualizaYDevuelveDto()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        repository.Seed(Producto.Crear("Monitor", null, 100m, 1));
        var service = CrearServicio(repository);
        var request = new ActualizarProductoRequest("Monitor Samsung 27", "Monitor de 27 pulgadas", 1000000m, 12);

        // Act
        var result = await service.ActualizarAsync(0, request);

        // Assert
        Assert.Equal(1, repository.Actualizaciones);
        Assert.Equal("Monitor Samsung 27", result.Nombre);
        Assert.Equal("Monitor de 27 pulgadas", result.Descripcion);
        Assert.Equal(1000000m, result.Precio);
        Assert.Equal(12, result.Stock);
    }

    [Fact]
    public async Task ActualizarAsync_ConRequestInvalido_LanzaRequestValidationExceptionYNoModifica()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        repository.Seed(Producto.Crear("Monitor", null, 100m, 1));
        var service = CrearServicio(repository);
        var request = new ActualizarProductoRequest("", null, 200m, 5);

        // Act
        var ex = await Record.ExceptionAsync(async () => await service.ActualizarAsync(0, request));

        // Assert
        _ = Assert.IsType<RequestValidationException>(ex);
        Assert.Equal(0, repository.Actualizaciones);
        Assert.Equal("Monitor", repository.Productos[0].Nombre);
        Assert.Equal(100m, repository.Productos[0].Precio);
    }

    [Fact]
    public async Task EliminarAsync_CuandoNoExiste_LanzaNotFoundException()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        var service = CrearServicio(repository);

        // Act
        var ex = await Record.ExceptionAsync(async () => await service.EliminarAsync(999));

        // Assert
        _ = Assert.IsType<NotFoundException>(ex);
        Assert.Equal(0, repository.Actualizaciones);
    }

    [Fact]
    public async Task EliminarAsync_CuandoExiste_DesactivaProducto()
    {
        // Arrange
        var repository = new FakeProductoRepository();
        repository.Seed(Producto.Crear("Monitor", null, 100m, 1));
        var service = CrearServicio(repository);

        // Act
        await service.EliminarAsync(0);

        // Assert
        Assert.False(repository.Productos[0].Activo);
        Assert.Equal(1, repository.Actualizaciones);
    }

    private static ProductoService CrearServicio(FakeProductoRepository repository)
        => new(repository, new ProductoRequestValidator());
}
