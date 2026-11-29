using Microsoft.EntityFrameworkCore;
using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Domain.Entities;
using PruebaTecnica.Infrastructure.Persistence;

namespace PruebaTecnica.Infrastructure.Repositories;

public sealed class ProductoRepository : IProductoRepository
{
    private readonly AppDbContext _context;

    public ProductoRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Producto>> ListarAsync(bool incluirInactivos, CancellationToken ct = default)
    {
        IQueryable<Producto> query = _context.Productos.AsNoTracking();

        if (!incluirInactivos)
        {
            query = query.Where(producto => producto.Activo);
        }

        return await query
            .OrderBy(producto => producto.Id)
            .ToListAsync(ct);
    }

    public Task<Producto?> ObtenerActivoPorIdAsync(int id, CancellationToken ct = default)
    {
        return _context.Productos
            .AsNoTracking()
            .FirstOrDefaultAsync(producto => producto.Id == id && producto.Activo, ct);
    }

    public async Task AgregarAsync(Producto producto, CancellationToken ct = default)
    {
        await _context.Productos.AddAsync(producto, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task ActualizarAsync(Producto producto, CancellationToken ct = default)
    {
        _context.Productos.Update(producto);
        await _context.SaveChangesAsync(ct);
    }
}
