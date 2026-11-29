using PruebaTecnica.Application.DTOs;

namespace PruebaTecnica.Application.Interfaces;

public interface ITokenService
{
    TokenResult CreateToken(string subject);
}
