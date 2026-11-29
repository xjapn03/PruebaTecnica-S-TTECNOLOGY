using System.Security.Cryptography;
using System.Text;
using PruebaTecnica.Application.Security;
using PruebaTecnica.Infrastructure.Security;

namespace PruebaTecnica.UnitTests.Infrastructure;

public sealed class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Verify_with_the_correct_password_returns_true()
    {
        // Arrange
        const string password = "Admin123!";
        var storedHash = CreateHash(password);

        // Act
        var result = _hasher.Verify(password, storedHash);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Verify_with_a_wrong_password_returns_false()
    {
        // Arrange
        const string password = "Admin123!";
        var storedHash = CreateHash(password);

        // Act
        var result = _hasher.Verify("wrong-password", storedHash);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-valid-hash")]
    [InlineData("abc:c2FsdA==:aGFzaA==")]
    public void Verify_with_malformed_input_returns_false(string? storedHash)
    {
        // Act
        var result = _hasher.Verify("Admin123!", storedHash);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Verify_with_iterations_below_the_minimum_returns_false()
    {
        // Arrange
        const string password = "Admin123!";
        var storedHash = CreateHash(password, PasswordHashPolicy.MinimumIterations - 1);

        // Act
        var result = _hasher.Verify(password, storedHash);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Verify_with_the_minimum_iterations_returns_true()
    {
        // Arrange
        const string password = "Admin123!";
        var storedHash = CreateHash(password, PasswordHashPolicy.MinimumIterations);

        // Act
        var result = _hasher.Verify(password, storedHash);

        // Assert
        Assert.True(result);
    }

    private static string CreateHash(string password, int? iterations = null)
    {
        var salt = Encoding.UTF8.GetBytes("unit-test-salt");
        var effectiveIterations = iterations ?? PasswordHashPolicy.MinimumIterations;
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, effectiveIterations, HashAlgorithmName.SHA256, 32);
        return $"{effectiveIterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }
}
