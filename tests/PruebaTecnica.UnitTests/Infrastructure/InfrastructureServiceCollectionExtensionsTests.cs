using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Infrastructure;
using PruebaTecnica.Infrastructure.Persistence;
using PruebaTecnica.Infrastructure.Repositories;

namespace PruebaTecnica.UnitTests.Infrastructure;

public sealed class InfrastructureServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddInfrastructure_throws_when_connection_string_is_missing(string? connectionString)
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(connectionString);

        // Act
        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddInfrastructure(configuration));

        // Assert
        Assert.Contains("ConnectionStrings:Default", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_registers_context_and_repository()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = BuildConfiguration(
            "Server=localhost;Database=PruebaTecnica;Integrated Security=True;TrustServerCertificate=True");

        // Act
        services.AddInfrastructure(configuration);

        // Assert
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repository = scope.ServiceProvider.GetRequiredService<IProductoRepository>();
        Assert.NotNull(context);
        Assert.IsType<ProductoRepository>(repository);
    }

    private static IConfiguration BuildConfiguration(string? connectionString)
    {
        var values = new Dictionary<string, string?>();
        if (connectionString is not null)
        {
            values["ConnectionStrings:Default"] = connectionString;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}
