using System.Diagnostics.CodeAnalysis;
using PruebaTecnica.Domain.Exceptions;

namespace PruebaTecnica.Domain.Entities;

public sealed class Producto
{
    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public decimal Precio { get; private set; }
    public int Stock { get; private set; }
    public bool Activo { get; private set; }
    public DateTime FechaCreacion { get; private set; }

    // Required by EF Core materialization.
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF Core materializes the entity through a parameterless constructor.")]
    private Producto()
    {
    }

    public static Producto Crear(string nombre, string? descripcion, decimal precio, int stock)
    {
        var producto = new Producto();
        producto.ActualizarDatos(nombre, descripcion, precio, stock);
        producto.Activo = true;
        producto.FechaCreacion = DateTime.UtcNow;
        return producto;
    }

    public void Actualizar(string nombre, string? descripcion, decimal precio, int stock)
    {
        ActualizarDatos(nombre, descripcion, precio, stock);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    private void ActualizarDatos(string nombre, string? descripcion, decimal precio, int stock)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new DomainException("El nombre es obligatorio");
        }

        if (nombre.Length > 100)
        {
            throw new DomainException("El nombre no puede superar 100 caracteres");
        }

        if (precio <= 0)
        {
            throw new DomainException("El precio debe ser mayor que 0");
        }

        if (stock < 0)
        {
            throw new DomainException("El stock no puede ser negativo");
        }

        Nombre = nombre.Trim();
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        Precio = precio;
        Stock = stock;
    }
}
