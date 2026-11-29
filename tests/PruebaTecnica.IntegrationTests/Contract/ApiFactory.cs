using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PruebaTecnica.Application.Interfaces;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly FakeProductoRepository _repository = new();

    public ApiFactory()
        : this("Testing")
    {
    }

    internal ApiFactory(string environment)
    {
        _environment = environment;
    }

    public FakeProductoRepository Repository => _repository;

    public HttpClient CreateAuthenticatedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestSecurity.CreateToken());
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);

        TestConfiguration.Apply(builder, TestConfiguration.FakeConnectionString);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IProductoRepository>();
            services.AddSingleton<IProductoRepository>(_repository);
        });
    }

    public void ResetDatabase()
    {
        _repository.Clear();
    }
}
