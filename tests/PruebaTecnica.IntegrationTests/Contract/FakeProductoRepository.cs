using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class FakeProductoRepository : IProductoRepository
{
    private readonly List<Producto> _productos = [];
    private int _nextId;

    public bool ThrowOnList { get; set; }

    public Task<IReadOnlyList<Producto>> ListarAsync(bool incluirInactivos, CancellationToken ct = default)
    {
        if (ThrowOnList)
        {
            throw new InvalidOperationException("database password leaked");
        }

        IReadOnlyList<Producto> productos = _productos
            .Where(producto => incluirInactivos || producto.Activo)
            .OrderBy(producto => producto.Id)
            .ToList();

        return Task.FromResult(productos);
    }

    public Task<Producto?> ObtenerActivoPorIdAsync(int id, CancellationToken ct = default)
    {
        var producto = _productos.FirstOrDefault(item => item.Id == id && item.Activo);
        return Task.FromResult(producto);
    }

    public Task AgregarAsync(Producto producto, CancellationToken ct = default)
    {
        typeof(Producto).GetProperty(nameof(Producto.Id))!.SetValue(producto, ++_nextId);
        _productos.Add(producto);
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Producto producto, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }

    public void Clear()
    {
        _productos.Clear();
        _nextId = 0;
        ThrowOnList = false;
    }
}
