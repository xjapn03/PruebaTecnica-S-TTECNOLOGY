namespace PruebaTecnica.Application.Interfaces;

public interface IPasswordHasher
{
    bool Verify(string? password, string? storedHash);
}
