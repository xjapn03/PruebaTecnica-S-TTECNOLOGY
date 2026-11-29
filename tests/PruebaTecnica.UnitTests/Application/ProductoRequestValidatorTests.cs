using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Validators;

namespace PruebaTecnica.UnitTests.Application;

public sealed class ProductoRequestValidatorTests
{
    private readonly ProductoRequestValidator _validator = new();

    [Fact]
    public async Task ValidateAsync_ConDescripcionMayorA500_DevuelveError()
    {
        // Arrange
        var request = new CrearProductoRequest("Monitor", new string('a', 501), 100m, 1);

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage == "La descripción no puede superar 500 caracteres");
    }

    [Fact]
    public async Task ValidateAsync_ConDescripcionDe500_EsValido()
    {
        // Arrange
        var request = new CrearProductoRequest("Monitor", new string('a', 500), 100m, 1);

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_ConPrecioDeTresDecimales_DevuelveError()
    {
        // Arrange
        var request = new CrearProductoRequest("Monitor", null, 1.234m, 1);

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage == "El precio no puede tener más de 2 decimales");
    }

    [Fact]
    public async Task ValidateAsync_ConPrecioFueraDelRango_DevuelveError()
    {
        // Arrange
        var request = new CrearProductoRequest("Monitor", null, 10000000000000000m, 1);

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage == "El precio está fuera del rango permitido");
    }

    [Fact]
    public async Task ValidateAsync_ConPrecioMaximoDeDecimal18_2_EsValido()
    {
        // Arrange
        var request = new CrearProductoRequest("Monitor", null, 9999999999999999.99m, 1);

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        Assert.True(result.IsValid);
    }
}
