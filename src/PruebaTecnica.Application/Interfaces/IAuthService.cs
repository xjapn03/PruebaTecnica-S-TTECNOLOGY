using PruebaTecnica.Application.DTOs;

namespace PruebaTecnica.Application.Interfaces;

public interface IAuthService
{
    Task<TokenResponse?> AutenticarAsync(TokenRequest request, CancellationToken ct = default);
}
