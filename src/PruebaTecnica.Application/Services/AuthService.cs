using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Application.Security;

namespace PruebaTecnica.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly SecurityOptions _options;

    public AuthService(
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        SecurityOptions options)
    {
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _options = options;
    }

    public Task<TokenResponse?> AutenticarAsync(TokenRequest request, CancellationToken ct = default)
    {
        var userMatches = string.Equals(request.Usuario, _options.AuthUser, StringComparison.Ordinal);
        var passwordMatches = _passwordHasher.Verify(request.Password, _options.AuthPasswordHash);

        if (!userMatches || !passwordMatches)
        {
            return Task.FromResult<TokenResponse?>(null);
        }

        var token = _tokenService.CreateToken(request.Usuario!);
        return Task.FromResult<TokenResponse?>(new TokenResponse(token.AccessToken, "Bearer", token.ExpiresInSeconds));
    }
}
