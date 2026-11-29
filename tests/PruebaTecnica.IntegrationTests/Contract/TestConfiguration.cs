using Microsoft.AspNetCore.Hosting;

namespace PruebaTecnica.IntegrationTests.Contract;

public static class TestConfiguration
{
    public const string FakeConnectionString =
        "Server=localhost;Database=PruebaTecnicaTests;Integrated Security=True;TrustServerCertificate=True";

    public static void Apply(IWebHostBuilder builder, string connectionString)
    {
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Security:JwtKey", TestSecurity.JwtKey);
        builder.UseSetting("Security:JwtIssuer", TestSecurity.Issuer);
        builder.UseSetting("Security:JwtAudience", TestSecurity.Audience);
        builder.UseSetting("Security:JwtExpirationMinutes", "60");
        builder.UseSetting("Security:AuthUser", TestSecurity.User);
        builder.UseSetting("Security:AuthPasswordHash", TestSecurity.PasswordHash);
        builder.UseSetting("Security:RequireHttps", "false");
    }
}
