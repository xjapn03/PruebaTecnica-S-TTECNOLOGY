using System.Net;
using System.Text;
using System.Text.Json;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class ErrorHandlingContractTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task PostMalformedJson_returns_400_problem_details(string environment)
    {
        // Arrange
        using var factory = new ApiFactory(environment);
        using var client = factory.CreateAuthenticatedClient();
        using var content = new StringContent("{\"nombre\":", Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/productos", content);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("mensaje").GetString()));
        Assert.Equal(0, json.RootElement.GetProperty("errores").GetArrayLength());
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Unhandled_error_returns_generic_500_without_stack_trace(string environment)
    {
        // Arrange
        using var factory = new ApiFactory(environment);
        factory.Repository.ThrowOnList = true;
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/productos");

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("database password", body);
        Assert.DoesNotContain("   at ", body);
    }
}
