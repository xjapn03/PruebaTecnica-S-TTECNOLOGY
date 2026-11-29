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
    }
}
