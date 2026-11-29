using System.Security.Cryptography;
using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Application.Security;

namespace PruebaTecnica.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltIndex = 1;
    private const int HashIndex = 2;

    public bool Verify(string? password, string? storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        var parts = storedHash.Split(':');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out var iterations) ||
            iterations < PasswordHashPolicy.MinimumIterations)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[SaltIndex]);
            var expectedHash = Convert.FromBase64String(parts[HashIndex]);
            if (salt.Length == 0 || expectedHash.Length == 0)
            {
                return false;
            }

            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
