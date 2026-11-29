using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Services;
using PruebaTecnica.Application.Validators;

namespace PruebaTecnica.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IValidator<IProductoRequest>, ProductoRequestValidator>();
        services.AddScoped<ProductoService>();

        return services;
    }
}
