using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PruebaTecnica.IntegrationTests.Contract;

namespace PruebaTecnica.IntegrationTests.Integration;

public sealed class SqlServerApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public SqlServerApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public HttpClient CreateAuthenticatedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestSecurity.CreateToken());
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        TestConfiguration.Apply(builder, _connectionString);
    }
}
