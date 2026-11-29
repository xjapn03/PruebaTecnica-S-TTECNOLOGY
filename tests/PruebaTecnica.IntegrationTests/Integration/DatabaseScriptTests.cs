namespace PruebaTecnica.IntegrationTests.Integration;

[Collection(SqlServerCollection.Name)]
public sealed class DatabaseScriptTests : IAsyncLifetime
{
    private static readonly string[] ExpectedColumns =
    {
        "Id", "Nombre", "Descripcion", "Precio", "Stock", "Activo", "FechaCreacion"
    };

    private readonly SqlServerFixture _fixture;

    public DatabaseScriptTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _fixture.ResetDatabaseAsync();
    }

    [Fact]
    public async Task Database_script_is_idempotent_and_seeds_three_products()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var script = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "database.sql"));

        // Act
        await SqlScriptRunner.ExecuteAsync(_fixture.ConnectionString, script);
        await SqlScriptRunner.ExecuteAsync(_fixture.ConnectionString, script);

        // Assert
        Assert.Equal(3, await _fixture.CountProductosAsync());
    }

    [Fact]
    public async Task Database_script_seeds_the_statement_products()
    {
        // Arrange
        await _fixture.ResetDatabaseAsync();
        var script = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "database.sql"));

        // Act
        await SqlScriptRunner.ExecuteAsync(_fixture.ConnectionString, script);

        // Assert
        Assert.Equal(
            new[]
            {
                new SqlServerFixture.SeedProducto("Laptop Lenovo", "Laptop empresarial", 2500000m, 10),
                new SqlServerFixture.SeedProducto("Mouse Logitech", "Mouse inalámbrico", 85000m, 25),
                new SqlServerFixture.SeedProducto("Teclado Mecánico", "Teclado mecánico RGB", 250000m, 15)
            },
            await _fixture.GetSeedProductsAsync());
    }

    [Fact]
    public async Task Database_schema_matches_the_canonical_columns()
    {
        // Act
        var columns = await _fixture.GetColumnNamesAsync();

        // Assert
        Assert.Equal(ExpectedColumns, columns);
    }
}
