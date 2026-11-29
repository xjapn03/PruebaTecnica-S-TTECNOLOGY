using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PruebaTecnica.Application.Security;

namespace PruebaTecnica.IntegrationTests.Contract;

public static class TestSecurity
{
    public const string JwtKey = "contract-test-jwt-key-with-at-least-32-bytes";
    public const string Issuer = "PruebaTecnicaTests";
    public const string Audience = "PruebaTecnicaTestsClients";
    public const string User = "admin";
    public const string Password = "Admin123!";

    public static readonly string PasswordHash = CreatePasswordHash(
        Password,
        "contract-test-salt",
        PasswordHashPolicy.MinimumIterations);

    public static string CreateToken(
        string algorithm = "HS256",
        string? key = null,
        string? issuer = null,
        string? audience = null,
        DateTime? notBefore = null,
        DateTime? expires = null,
        string? subject = null)
    {
        var now = DateTime.UtcNow;
        var header = new Dictionary<string, object>
        {
            ["alg"] = algorithm,
            ["typ"] = "JWT"
        };
        var payload = new Dictionary<string, object>
        {
            ["iss"] = issuer ?? Issuer,
            ["aud"] = audience ?? Audience,
            ["sub"] = subject ?? User,
            ["jti"] = Guid.NewGuid().ToString("N"),
            ["iat"] = new DateTimeOffset(now).ToUnixTimeSeconds(),
            ["nbf"] = new DateTimeOffset(notBefore ?? now.AddSeconds(-1)).ToUnixTimeSeconds(),
            ["exp"] = new DateTimeOffset(expires ?? now.AddMinutes(60)).ToUnixTimeSeconds()
        };

        var unsigned = $"{Base64Url(JsonSerializer.SerializeToUtf8Bytes(header))}.{Base64Url(JsonSerializer.SerializeToUtf8Bytes(payload))}";
        if (algorithm == "none")
        {
            return $"{unsigned}.";
        }

        var signingKey = Encoding.UTF8.GetBytes(key ?? JwtKey);
        var bytes = Encoding.UTF8.GetBytes(unsigned);
        var signature = algorithm == "HS512"
            ? HMACSHA512.HashData(signingKey, bytes)
            : HMACSHA256.HashData(signingKey, bytes);

        return $"{unsigned}.{Base64Url(signature)}";
    }

    private static string CreatePasswordHash(string password, string saltText, int iterations)
    {
        var salt = Encoding.UTF8.GetBytes(saltText);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return $"{iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    private static string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
