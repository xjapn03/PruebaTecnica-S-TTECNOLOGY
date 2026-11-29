using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace PruebaTecnica.IntegrationTests.Integration;

public static partial class SqlScriptRunner
{
    private const int CommandTimeoutSeconds = 120;

    public static async Task ExecuteAsync(
        string connectionString,
        string script,
        CancellationToken cancellationToken = default)
    {
        var batches = BatchSeparator()
            .Split(script)
            .Where(batch => !string.IsNullOrWhiteSpace(batch));

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var batch in batches)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = batch;
            command.CommandTimeout = CommandTimeoutSeconds;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    [GeneratedRegex(@"^\s*GO\s*(?:\d+)?\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex BatchSeparator();
}
