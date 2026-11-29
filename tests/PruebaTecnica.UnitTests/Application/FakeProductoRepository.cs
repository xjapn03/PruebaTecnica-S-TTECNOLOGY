using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.UnitTests.Application;

internal sealed class FakeProductoRepository : IProductoRepository
{
    private readonly List<Producto> _productos = [];

    public IReadOnlyList<Producto> Productos => _productos;

    public int Agregados { get; private set; }

    public int Actualizaciones { get; private set; }

    public void Seed(params Producto[] productos) => _productos.AddRange(productos);

    public Task<IReadOnlyList<Producto>> ListarAsync(bool incluirInactivos, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Producto>>(
            _productos.Where(p => incluirInactivos || p.Activo).ToList());

    public Task<Producto?> ObtenerActivoPorIdAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_productos.FirstOrDefault(p => p.Id == id && p.Activo));

    public Task AgregarAsync(Producto producto, CancellationToken ct = default)
    {
        _productos.Add(producto);
        Agregados++;
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Producto producto, CancellationToken ct = default)
    {
        _ = producto;
        Actualizaciones++;
        return Task.CompletedTask;
    }
}
