using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.Application.DTOs;

public sealed record ProductoDto(
    int Id,
    string Nombre,
    string? Descripcion,
    decimal Precio,
    int Stock,
    bool Activo,
    DateTime FechaCreacion)
{
    public static ProductoDto FromEntity(Producto producto) => new(
        producto.Id,
        producto.Nombre,
        producto.Descripcion,
        producto.Precio,
        producto.Stock,
        producto.Activo,
        producto.FechaCreacion);
}
