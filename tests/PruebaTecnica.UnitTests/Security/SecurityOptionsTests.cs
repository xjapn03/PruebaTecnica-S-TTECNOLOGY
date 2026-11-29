using PruebaTecnica.Application.Security;

namespace PruebaTecnica.UnitTests.Security;

public sealed class SecurityOptionsTests
{
    [Fact]
    public void Defaults_enable_swagger_and_disable_https()
    {
        // Act
        var options = new SecurityOptions();

        // Assert
        Assert.True(options.EnableSwagger);
        Assert.False(options.RequireHttps);
    }

    [Fact]
    public void Validate_with_valid_values_does_not_throw()
    {
        // Arrange
        var options = ValidOptions();

        // Act
        var exception = Record.Exception(options.Validate);

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void Validate_with_a_short_jwt_key_throws()
    {
        // Arrange
        var options = ValidOptions();
        options.JwtKey = "short";

        // Act
        var exception = Record.Exception(options.Validate);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Theory]
    [InlineData("", "audience")]
    [InlineData("issuer", "")]
    public void Validate_with_missing_issuer_or_audience_throws(string issuer, string audience)
    {
        // Arrange
        var options = ValidOptions();
        options.JwtIssuer = issuer;
        options.JwtAudience = audience;

        // Act
        var exception = Record.Exception(options.Validate);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void Validate_with_a_non_positive_expiration_throws()
    {
        // Arrange
        var options = ValidOptions();
        options.JwtExpirationMinutes = 0;

        // Act
        var exception = Record.Exception(options.Validate);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Theory]
    [InlineData("", "hash")]
    [InlineData("admin", "")]
    public void Validate_with_missing_credentials_throws(string user, string hash)
    {
        // Arrange
        var options = ValidOptions();
        options.AuthUser = user;
        options.AuthPasswordHash = hash;

        // Act
        var exception = Record.Exception(options.Validate);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    private static SecurityOptions ValidOptions()
    {
        return new SecurityOptions
        {
            JwtKey = "test-key-with-at-least-32-bytes-long",
            JwtIssuer = "PruebaTecnicaTests",
            JwtAudience = "PruebaTecnicaTestsClients",
            JwtExpirationMinutes = 60,
            AuthUser = "admin",
            AuthPasswordHash = "100000:c2FsdA==:aGFzaA=="
        };
    }
}
