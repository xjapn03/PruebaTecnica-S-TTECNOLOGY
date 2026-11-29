using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Application.Security;

namespace PruebaTecnica.Infrastructure.Security;

public sealed class JwtTokenService : ITokenService
{
    private readonly SecurityOptions _options;
    private readonly JwtSecurityTokenHandler _handler = new();

    public JwtTokenService(SecurityOptions options)
    {
        _options = options;
    }

    public TokenResult CreateToken(string subject)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_options.JwtExpirationMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(
                JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.JwtKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.JwtIssuer,
            audience: _options.JwtAudience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: credentials);

        return new TokenResult(
            _handler.WriteToken(token),
            (int)(expires - now).TotalSeconds);
    }
}
