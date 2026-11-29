using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class HardeningContractTests
{
    [Fact]
    public async Task Production_rejects_unknown_host_headers()
    {
        // Arrange
        using var factory = new ApiFactory("Production");
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Host = "evil.example";

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Https_redirection_can_be_enabled_with_configuration()
    {
        // Arrange
        using var factory = new ApiFactory(new Dictionary<string, string>
        {
            ["Security:RequireHttps"] = "true"
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("https", response.Headers.Location!.Scheme);
    }

    [Fact]
    public async Task Swagger_can_be_disabled_with_configuration()
    {
        // Arrange
        using var factory = new ApiFactory(new Dictionary<string, string>
        {
            ["Security:EnableSwagger"] = "false"
        });
        using var client = factory.CreateClient();

        // Act
        var swagger = await client.GetAsync("/swagger/index.html");
        var openApi = await client.GetAsync("/openapi/v1.json");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, swagger.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
    }
}
