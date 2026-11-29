namespace PruebaTecnica.Application.DTOs;

public sealed record CrearProductoRequest(
    string Nombre,
    string? Descripcion,
    decimal Precio,
    int Stock) : IProductoRequest;
