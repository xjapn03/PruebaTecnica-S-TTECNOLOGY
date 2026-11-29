using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PruebaTecnica.Application.DTOs;
using PruebaTecnica.IntegrationTests.Contract;

namespace PruebaTecnica.IntegrationTests.Integration;

[Collection(SqlServerCollection.Name)]
public sealed class ApiIntegrationTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private HttpClient _client = null!;

    public ApiIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _client = _fixture.Factory.CreateAuthenticatedClient();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetProductos_returns_200_and_an_empty_list_when_no_rows_exist()
    {
        // Act
        var response = await _client.GetAsync("/api/productos");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task PostProducto_returns_201_with_location_and_persists_the_row()
    {
        // Arrange
        var request = new CrearProductoRequest("Monitor Samsung", "Monitor de 27 pulgadas", 950000m, 8);

        // Act
        var response = await _client.PostAsJsonAsync("/api/productos", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith("/api/productos/", response.Headers.Location!.OriginalString);

        var created = await response.Content.ReadFromJsonAsync<ProductoDto>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal("Monitor Samsung", created.Nombre);
        Assert.True(created.Activo);
        Assert.Equal(1, await _fixture.CountProductosAsync());

        var getResponse = await _client.GetAsync($"/api/productos/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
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
    public async Task PostProducto_returns_400_with_validation_errors()
    {
        // Arrange
        var request = new CrearProductoRequest(string.Empty, null, 0m, -1);

        // Act
        var response = await _client.PostAsJsonAsync("/api/productos", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("mensaje").GetString()));
        Assert.True(json.RootElement.GetProperty("errores").GetArrayLength() > 0);
        Assert.Equal(0, await _fixture.CountProductosAsync());
    }

    [Fact]
    public async Task Write_endpoints_return_401_without_a_token()
    {
        // Arrange
        using var anonymous = _fixture.Factory.CreateClient();
        var request = new CrearProductoRequest("Monitor Samsung", null, 10m, 1);

        // Act
        var post = await anonymous.PostAsJsonAsync("/api/productos", request);
        var put = await anonymous.PutAsJsonAsync("/api/productos/1", request);
        var delete = await anonymous.DeleteAsync("/api/productos/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
        Assert.Equal(0, await _fixture.CountProductosAsync());
    }

    [Fact]
    public async Task PutProducto_returns_200_and_updates_the_persisted_row()
    {
        // Arrange
        var created = await CreateProductoAsync("Silla");
        var persistedResponse = await _client.GetAsync($"/api/productos/{created.Id}");
        var persisted = await persistedResponse.Content.ReadFromJsonAsync<ProductoDto>();
        Assert.NotNull(persisted);
        var request = new ActualizarProductoRequest("Silla ergonomica", "Soporte lumbar", 120m, 6);

        // Act
        var response = await _client.PutAsJsonAsync($"/api/productos/{created.Id}", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ProductoDto>();
        Assert.NotNull(updated);
        Assert.Equal("Silla ergonomica", updated.Nombre);
        Assert.Equal("Soporte lumbar", updated.Descripcion);
        Assert.Equal(120m, updated.Precio);
        Assert.Equal(6, updated.Stock);
        Assert.True(updated.Activo);
        Assert.Equal(persisted.FechaCreacion, updated.FechaCreacion);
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
    public async Task DeleteProducto_returns_204_and_performs_a_logical_delete()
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

        Assert.Equal(1, await _fixture.CountProductosAsync());
        Assert.False(await _fixture.IsActivoAsync(created.Id));
    }

    [Fact]
    public async Task DeleteProducto_returns_404_when_already_deleted()
    {
        // Arrange
        var created = await CreateProductoAsync("Escritorio");
        var firstDelete = await _client.DeleteAsync($"/api/productos/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, firstDelete.StatusCode);

        // Act
        var secondDelete = await _client.DeleteAsync($"/api/productos/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, secondDelete.StatusCode);
    }

    [Fact]
    public async Task GetProductos_returns_only_active_products()
    {
        // Arrange
        var active = await CreateProductoAsync("Laptop");
        var deleted = await CreateProductoAsync("Mouse");
        await _client.DeleteAsync($"/api/productos/{deleted.Id}");

        // Act
        var response = await _client.GetAsync("/api/productos");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await ReadJsonAsync(response);
        Assert.Equal(1, json.RootElement.GetArrayLength());
        Assert.Equal(active.Id, json.RootElement[0].GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task GetProductos_with_incluirInactivos_returns_soft_deleted_rows()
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
    public async Task GetProductos_with_incluirInactivos_without_a_token_returns_401()
    {
        // Arrange
        using var anonymous = _fixture.Factory.CreateClient();

        // Act
        var response = await anonymous.GetAsync("/api/productos?incluirInactivos=true");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_endpoint_issues_a_token_that_can_write_to_sql_server()
    {
        // Arrange
        using var client = _fixture.Factory.CreateClient();
        var request = new CrearProductoRequest("Teclado", null, 80m, 5);

        // Act
        var tokenResponse = await client.PostAsJsonAsync("/api/auth/token", new
        {
            usuario = TestSecurity.User,
            password = TestSecurity.Password
        });
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);

        using var tokenJson = await ReadJsonAsync(tokenResponse);
        var token = tokenJson.RootElement.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.PostAsJsonAsync("/api/productos", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, await _fixture.CountProductosAsync());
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
