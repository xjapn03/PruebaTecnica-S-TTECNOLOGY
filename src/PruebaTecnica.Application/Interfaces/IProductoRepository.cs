using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.Application.Interfaces;

public interface IProductoRepository
{
    Task<IReadOnlyList<Producto>> ListarAsync(bool incluirInactivos, CancellationToken ct = default);

    Task<Producto?> ObtenerActivoPorIdAsync(int id, CancellationToken ct = default);

    Task AgregarAsync(Producto producto, CancellationToken ct = default);

    Task ActualizarAsync(Producto producto, CancellationToken ct = default);
}
