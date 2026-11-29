using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Exceptions;
using PruebaTecnica.Application.Services;

namespace PruebaTecnica.Api.Endpoints;

public static class ProductoEndpoints
{
    public static IEndpointRouteBuilder MapProductoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/productos").WithTags("Productos");

        group.MapGet("", async (bool? incluirInactivos, ProductoService service, HttpContext httpContext, CancellationToken ct) =>
            {
                var includeInactive = incluirInactivos ?? false;

                if (includeInactive && httpContext.User.Identity?.IsAuthenticated != true)
                {
                    httpContext.Response.Headers.WWWAuthenticate = "Bearer";
                    throw new UnauthorizedException("Se requiere autenticación para consultar productos inactivos.");
                }

                var productos = await service.ListarAsync(includeInactive, ct);
                return Results.Ok(productos);
            })
            .WithName("ListarProductos")
            .Produces<IReadOnlyList<ProductoDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/{id:int}", async (int id, ProductoService service, CancellationToken ct) =>
            {
                var producto = await service.ObtenerPorIdAsync(id, ct);
                return Results.Ok(producto);
            })
            .WithName("ObtenerProducto")
            .Produces<ProductoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", async (CrearProductoRequest request, ProductoService service, CancellationToken ct) =>
            {
                var producto = await service.CrearAsync(request, ct);
                return Results.Created($"/api/productos/{producto.Id}", producto);
            })
            .WithName("CrearProducto")
            .RequireAuthorization()
            .Produces<ProductoDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{id:int}", async (int id, ActualizarProductoRequest request, ProductoService service, CancellationToken ct) =>
            {
                var producto = await service.ActualizarAsync(id, request, ct);
                return Results.Ok(producto);
            })
            .WithName("ActualizarProducto")
            .RequireAuthorization()
            .Produces<ProductoDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:int}", async (int id, ProductoService service, CancellationToken ct) =>
            {
                await service.EliminarAsync(id, ct);
                return Results.NoContent();
            })
            .WithName("EliminarProducto")
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
