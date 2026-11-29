using System.Net;

namespace PruebaTecnica.Application.Security;

public sealed class SecurityOptions
{
    public const int MinimumJwtKeyBytes = 32;

    public string JwtKey { get; set; } = string.Empty;

    public string JwtIssuer { get; set; } = string.Empty;

    public string JwtAudience { get; set; } = string.Empty;

    public int JwtExpirationMinutes { get; set; } = 60;

    public string AuthUser { get; set; } = string.Empty;

    public string AuthPasswordHash { get; set; } = string.Empty;

    public bool RequireHttps { get; set; }

    public bool EnableSwagger { get; set; } = true;

    public string[] KnownProxies { get; set; } = [];

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(JwtKey) || System.Text.Encoding.UTF8.GetByteCount(JwtKey) < MinimumJwtKeyBytes)
        {
            throw new InvalidOperationException($"Security:JwtKey must be at least {MinimumJwtKeyBytes} bytes.");
        }

        if (string.IsNullOrWhiteSpace(JwtIssuer) || string.IsNullOrWhiteSpace(JwtAudience))
        {
            throw new InvalidOperationException("Security:JwtIssuer and Security:JwtAudience are required.");
        }

        if (JwtExpirationMinutes <= 0)
        {
            throw new InvalidOperationException("Security:JwtExpirationMinutes must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(AuthUser) || string.IsNullOrWhiteSpace(AuthPasswordHash))
        {
            throw new InvalidOperationException("Security:AuthUser and Security:AuthPasswordHash are required.");
        }

        ValidatePasswordHash(AuthPasswordHash);

        foreach (var proxy in KnownProxies)
        {
            if (!IPAddress.TryParse(proxy, out _))
            {
                throw new InvalidOperationException($"Security:KnownProxies contains an invalid IP address: {proxy}.");
            }
        }
    }

    private static void ValidatePasswordHash(string passwordHash)
    {
        var parts = passwordHash.Split(':');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out var iterations) ||
            iterations < PasswordHashPolicy.MinimumIterations)
        {
            throw new InvalidOperationException(
                $"Security:AuthPasswordHash must use at least {PasswordHashPolicy.MinimumIterations} PBKDF2 iterations.");
        }

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var hash = Convert.FromBase64String(parts[2]);
            if (salt.Length == 0 || hash.Length == 0)
            {
                throw new InvalidOperationException("Security:AuthPasswordHash salt and hash must not be empty.");
            }
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "Security:AuthPasswordHash must use the iterations:saltBase64:hashBase64 format.");
        }
    }
}
