namespace PruebaTecnica.Application.DTOs;

public sealed record ActualizarProductoRequest(
    string Nombre,
    string? Descripcion,
    decimal Precio,
    int Stock) : IProductoRequest;
