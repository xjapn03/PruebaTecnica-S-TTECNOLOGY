using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PruebaTecnica.Application.DTOs;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class ProductoEndpointsContractTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ProductoEndpointsContractTests(ApiFactory factory)
    {
        _factory = factory;
        _factory.ResetDatabase();
        _client = factory.CreateAuthenticatedClient();
    }

    [Fact]
    public async Task GetProductos_returns_200_and_the_active_products()
    {
        // Arrange
        await CreateProductoAsync("Laptop");
        await CreateProductoAsync("Mouse");

        // Act
        var response = await _client.GetAsync("/api/productos");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(2, json.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task GetProductos_with_incluirInactivos_without_a_token_returns_401()
    {
        // Arrange
        using var anonymous = _factory.CreateClient();

        // Act
        var response = await anonymous.GetAsync("/api/productos?incluirInactivos=true");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProductos_with_incluirInactivos_and_a_token_returns_inactive_products()
    {
        // Arrange
        var created = await CreateProductoAsync("Temporal");
        var deleteResponse = await _client.DeleteAsync($"/api/productos/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Act
        var response = await _client.GetAsync("/api/productos?incluirInactivos=true");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        var producto = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal(created.Id, producto.GetProperty("id").GetInt32());
        Assert.False(producto.GetProperty("activo").GetBoolean());
    }

    [Fact]
    public async Task GetProductoById_returns_200_when_the_product_exists()
    {
        // Arrange
        var created = await CreateProductoAsync("Laptop");

        // Act
        var response = await _client.GetAsync($"/api/productos/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(created.Id, json.RootElement.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task GetProductoById_returns_404_with_problem_details_when_missing()
    {
        // Act
        var response = await _client.GetAsync("/api/productos/9999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(404, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("mensaje").GetString()));
        Assert.Equal(0, json.RootElement.GetProperty("errores").GetArrayLength());
    }

    [Fact]
    public async Task PostProducto_returns_201_with_location_and_body()
    {
        // Arrange
        var request = new CrearProductoRequest("Teclado", "Teclado mecanico", 80m, 5);

        // Act
        var response = await _client.PostAsJsonAsync("/api/productos", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith("/api/productos/", response.Headers.Location!.OriginalString);
        using var json = await ReadJsonAsync(response);
        Assert.True(json.RootElement.GetProperty("id").GetInt32() > 0);
        Assert.Equal("Teclado", json.RootElement.GetProperty("nombre").GetString());
    }

    [Fact]
    public async Task PostProducto_returns_400_with_validation_errors()
    {
        // Arrange
        var request = new CrearProductoRequest(string.Empty, null, 0m, -1);

        // Act
        var response = await _client.PostAsJsonAsync("/api/productos", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("mensaje").GetString()));
        Assert.True(json.RootElement.GetProperty("errores").GetArrayLength() > 0);
    }

    [Fact]
    public async Task PutProducto_returns_200_and_updates_the_product()
    {
        // Arrange
        var created = await CreateProductoAsync("Silla");
        var request = new ActualizarProductoRequest("Silla ergonomica", "Soporte lumbar", 120m, 6);

        // Act
        var response = await _client.PutAsJsonAsync($"/api/productos/{created.Id}", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal("Silla ergonomica", json.RootElement.GetProperty("nombre").GetString());
        Assert.Equal(120m, json.RootElement.GetProperty("precio").GetDecimal());
    }

    [Fact]
    public async Task PutProducto_returns_404_when_missing()
    {
        // Arrange
        var request = new ActualizarProductoRequest("Silla", null, 120m, 6);

        // Act
        var response = await _client.PutAsJsonAsync("/api/productos/9999", request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteProducto_returns_204_and_soft_deletes()
    {
        // Arrange
        var created = await CreateProductoAsync("Escritorio");

        // Act
        var response = await _client.DeleteAsync($"/api/productos/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var getResponse = await _client.GetAsync($"/api/productos/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        var listResponse = await _client.GetAsync("/api/productos");
        using var json = await ReadJsonAsync(listResponse);
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task Responses_include_security_headers()
    {
        // Act
        var response = await _client.GetAsync("/api/productos");

        // Assert
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    private async Task<ProductoDto> CreateProductoAsync(string nombre)
    {
        var request = new CrearProductoRequest(nombre, "Producto de prueba", 10m, 1);
        var response = await _client.PostAsJsonAsync("/api/productos", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductoDto>())!;
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }
}
