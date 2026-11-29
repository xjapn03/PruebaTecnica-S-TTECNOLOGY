using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PruebaTecnica.Application.DTOs;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class AuthContractTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthContractTests(ApiFactory factory)
    {
        _factory = factory;
        _factory.ResetDatabase();
    }

    [Fact]
    public async Task PostToken_with_valid_credentials_returns_a_bearer_token()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/token", new
        {
            usuario = TestSecurity.User,
            password = TestSecurity.Password
        });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("accessToken").GetString()));
        Assert.Equal("Bearer", json.RootElement.GetProperty("tokenType").GetString());
        Assert.Equal(3600, json.RootElement.GetProperty("expiresIn").GetInt32());
    }

    [Fact]
    public async Task PostToken_with_invalid_credentials_returns_a_generic_401()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/token", new
        {
            usuario = TestSecurity.User,
            password = "wrong-password"
        });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Credenciales inválidas", json.RootElement.GetProperty("mensaje").GetString());
        Assert.DoesNotContain(TestSecurity.Password, body);
        Assert.DoesNotContain("wrong-password", body);
    }

    [Fact]
    public async Task Write_endpoints_require_authentication()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var create = new CrearProductoRequest("Laptop", null, 10m, 1);
        var update = new ActualizarProductoRequest("Laptop", null, 20m, 2);

        // Act
        var post = await client.PostAsJsonAsync("/api/productos", create);
        var put = await client.PutAsJsonAsync("/api/productos/1", update);
        var delete = await client.DeleteAsync("/api/productos/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
    }

    [Fact]
    public async Task PostProducto_with_a_valid_token_returns_201()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var request = new CrearProductoRequest("Laptop", null, 10m, 1);

        // Act
        var response = await SendAuthorizedAsync(client, HttpMethod.Post, "/api/productos", request, TestSecurity.CreateToken());

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostProducto_with_an_expired_token_returns_401()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var now = DateTime.UtcNow;
        var token = TestSecurity.CreateToken(notBefore: now.AddMinutes(-10), expires: now.AddMinutes(-5));

        // Act
        var response = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            "/api/productos",
            new CrearProductoRequest("Laptop", null, 10m, 1),
            token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostProducto_with_an_invalid_signature_returns_401()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var token = TestSecurity.CreateToken(key: "another-key-with-at-least-32-bytes-for-tests");

        // Act
        var response = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            "/api/productos",
            new CrearProductoRequest("Laptop", null, 10m, 1),
            token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostProducto_with_alg_none_returns_401()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var token = TestSecurity.CreateToken(algorithm: "none");

        // Act
        var response = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            "/api/productos",
            new CrearProductoRequest("Laptop", null, 10m, 1),
            token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostProducto_with_hs512_returns_401()
    {
        // Arrange
        using var client = _factory.CreateClient();
        var token = TestSecurity.CreateToken(algorithm: "HS512");

        // Act
        var response = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            "/api/productos",
            new CrearProductoRequest("Laptop", null, 10m, 1),
            token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("wrong-issuer", TestSecurity.Audience)]
    [InlineData(TestSecurity.Issuer, "wrong-audience")]
    public async Task PostProducto_with_wrong_issuer_or_audience_returns_401(string issuer, string audience)
    {
        // Arrange
        using var client = _factory.CreateClient();
        var token = TestSecurity.CreateToken(issuer: issuer, audience: audience);

        // Act
        var response = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            "/api/productos",
            new CrearProductoRequest("Laptop", null, 10m, 1),
            token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProductos_remains_public()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/productos");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PostToken_is_rate_limited()
    {
        // Arrange
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        HttpResponseMessage? response = null;

        // Act
        for (var i = 0; i < 11; i++)
        {
            response = await client.PostAsJsonAsync("/api/auth/token", new
            {
                usuario = TestSecurity.User,
                password = "wrong-password"
            });
        }

        // Assert
        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_exposes_the_bearer_security_scheme()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/openapi/v1.json");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // Assert
        var scheme = json.RootElement
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", scheme.GetProperty("bearerFormat").GetString());
    }

    private static async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        object body,
        string token)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }
}
