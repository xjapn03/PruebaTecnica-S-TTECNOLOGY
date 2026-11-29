using Microsoft.AspNetCore.RateLimiting;
using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Exceptions;
using PruebaTecnica.Application.Interfaces;

namespace PruebaTecnica.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/token", async (TokenRequest request, IAuthService authService, CancellationToken ct) =>
            {
                var token = await authService.AutenticarAsync(request, ct);
                if (token is null)
                {
                    throw new UnauthorizedException("Credenciales inválidas");
                }

                return Results.Ok(token);
            })
            .WithName("CrearToken")
            .AllowAnonymous()
            .RequireRateLimiting("auth")
            .Produces<TokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return endpoints;
    }
}
