using System.Globalization;
using Microsoft.Data.SqlClient;

namespace PruebaTecnica.IntegrationTests.Integration;

[Collection(SqlServerCollection.Name)]
public sealed class ApplicationLoginTests : IAsyncLifetime
{
    private const string Password = "App_Test_P@ssw0rd!";

    private readonly SqlServerFixture _fixture;

    public ApplicationLoginTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await _fixture.ResetDatabaseAsync();
    }

    [Fact]
    public async Task Application_login_can_read_write_and_update_but_not_delete()
    {
        // Arrange
        await _fixture.CreateApplicationLoginAsync(Password);
        await using var connection = new SqlConnection(
            _fixture.CreateApplicationConnectionString(Password));
        await connection.OpenAsync();

        // Act + Assert: SELECT
        await using (var select = connection.CreateCommand())
        {
            select.CommandText = "SELECT COUNT(*) FROM dbo.Productos;";
            var count = await select.ExecuteScalarAsync();
            Assert.Equal(0, Convert.ToInt32(count, CultureInfo.InvariantCulture));
        }

        // Act + Assert: INSERT
        int id;
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText =
                "INSERT INTO dbo.Productos (Nombre, Precio, Stock, Activo, FechaCreacion) " +
                "OUTPUT INSERTED.Id VALUES (@nombre, @precio, @stock, 1, GETUTCDATE());";
            insert.Parameters.AddWithValue("@nombre", "App Login Test");
            insert.Parameters.AddWithValue("@precio", 10m);
            insert.Parameters.AddWithValue("@stock", 1);
            id = (int)(await insert.ExecuteScalarAsync())!;
        }

        // Act + Assert: UPDATE
        await using (var update = connection.CreateCommand())
        {
            update.CommandText = "UPDATE dbo.Productos SET Stock = 2 WHERE Id = @id;";
            update.Parameters.AddWithValue("@id", id);
            Assert.Equal(1, await update.ExecuteNonQueryAsync());
        }

        // Act + Assert: DELETE is denied
        await using (var delete = connection.CreateCommand())
        {
            delete.CommandText = "DELETE FROM dbo.Productos WHERE Id = @id;";
            delete.Parameters.AddWithValue("@id", id);

            var exception = await Assert.ThrowsAsync<SqlException>(
                () => delete.ExecuteNonQueryAsync());

            Assert.Equal(229, exception.Number);
        }
    }
}
