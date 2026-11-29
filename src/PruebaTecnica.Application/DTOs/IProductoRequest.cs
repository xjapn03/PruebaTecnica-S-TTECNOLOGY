namespace PruebaTecnica.Application.DTOs;

public interface IProductoRequest
{
    string Nombre { get; }
    string? Descripcion { get; }
    decimal Precio { get; }
    int Stock { get; }
}
