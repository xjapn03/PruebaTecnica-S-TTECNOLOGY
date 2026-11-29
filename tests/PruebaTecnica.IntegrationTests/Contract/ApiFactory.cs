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
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Default",
            "Server=localhost;Database=PruebaTecnicaTests;Integrated Security=True;TrustServerCertificate=True");
    }

    public FakeProductoRepository Repository => _repository;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);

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
