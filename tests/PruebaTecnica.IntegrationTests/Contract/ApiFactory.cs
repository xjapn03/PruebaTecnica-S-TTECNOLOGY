using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PruebaTecnica.Application.Interfaces;

namespace PruebaTecnica.IntegrationTests.Api;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly FakeProductoRepository _repository = new();

    public ApiFactory()
    {
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Default",
            "Server=localhost;Database=PruebaTecnicaTests;Integrated Security=True;TrustServerCertificate=True");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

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
