using System.Globalization;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace PruebaTecnica.IntegrationTests.Integration;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string DatabaseName = "PruebaTecnica";

    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public SqlServerApiFactory Factory { get; private set; } = null!;

    public string ConnectionString => BuildConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var script = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "database.sql"));

        await SqlScriptRunner.ExecuteAsync(_container.GetConnectionString(), script);

        Factory = new SqlServerApiFactory(ConnectionString);
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        await ExecuteAsync("DELETE FROM PruebaTecnica.dbo.Productos;");
    }

    public async Task<int> CountProductosAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM PruebaTecnica.dbo.Productos;";
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    public async Task<bool?> IsActivoAsync(int id)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Activo FROM PruebaTecnica.dbo.Productos WHERE Id = @id;";
        command.Parameters.AddWithValue("@id", id);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull
            ? null
            : Convert.ToBoolean(result, CultureInfo.InvariantCulture);
    }

    public async Task CreateApplicationLoginAsync(string password, CancellationToken cancellationToken = default)
    {
        var script = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "create-app-login.sql"),
            cancellationToken);

        script = script.Replace(
            "$(APP_PASSWORD)",
            password.Replace("'", "''", StringComparison.Ordinal),
            StringComparison.Ordinal);

        var masterConnectionString = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master"
        };

        await SqlScriptRunner.ExecuteAsync(masterConnectionString.ConnectionString, script, cancellationToken);
    }

    public string CreateApplicationConnectionString(string password)
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString)
        {
            UserID = "pruebatecnica_app",
            Password = password,
            IntegratedSecurity = false
        };
        return builder.ConnectionString;
    }

    public async Task<IReadOnlyList<SeedProducto>> GetSeedProductsAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT Nombre, Descripcion, Precio, Stock " +
            "FROM PruebaTecnica.dbo.Productos ORDER BY Id;";

        var rows = new List<SeedProducto>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new SeedProducto(
                reader.GetString(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetDecimal(2),
                reader.GetInt32(3)));
        }

        return rows;
    }

    public sealed record SeedProducto(string Nombre, string? Descripcion, decimal Precio, int Stock);

    public async Task<IReadOnlyList<string>> GetColumnNamesAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COLUMN_NAME FROM PruebaTecnica.INFORMATION_SCHEMA.COLUMNS " +
            "WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'Productos' " +
            "ORDER BY ORDINAL_POSITION;";

        var columns = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        return columns;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private string BuildConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = DatabaseName
        };
        return builder.ConnectionString;
    }
}
