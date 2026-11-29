using Microsoft.EntityFrameworkCore;
using PruebaTecnica.Domain.Entities;
using PruebaTecnica.Infrastructure.Persistence;
using PruebaTecnica.Infrastructure.Repositories;

namespace PruebaTecnica.UnitTests.Infrastructure;

public sealed class ProductoRepositoryTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ProductoRepository _repository;

    public ProductoRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _repository = new ProductoRepository(_context);
    }

    [Fact]
    public async Task ListarAsync_without_inactive_returns_only_active_products_ordered_by_id()
    {
        // Arrange
        var activo = Producto.Crear("Activo", null, 10m, 1);
        var inactivo = Producto.Crear("Inactivo", null, 20m, 2);
        inactivo.Desactivar();
        await _context.Productos.AddRangeAsync(activo, inactivo);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ListarAsync(incluirInactivos: false);

        // Assert
        var producto = Assert.Single(result);
        Assert.Equal("Activo", producto.Nombre);
    }

    [Fact]
    public async Task ListarAsync_with_inactive_returns_all_products_ordered_by_id()
    {
        // Arrange
        var activo = Producto.Crear("Activo", null, 10m, 1);
        var inactivo = Producto.Crear("Inactivo", null, 20m, 2);
        inactivo.Desactivar();
        await _context.Productos.AddRangeAsync(activo, inactivo);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ListarAsync(incluirInactivos: true);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Activo", result[0].Nombre);
        Assert.Equal("Inactivo", result[1].Nombre);
        Assert.False(result[1].Activo);
    }

    [Fact]
    public async Task ObtenerActivoPorIdAsync_returns_active_product()
    {
        // Arrange
        var producto = Producto.Crear("Mouse", "Mouse inalambrico", 25m, 5);
        await _context.Productos.AddAsync(producto);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ObtenerActivoPorIdAsync(producto.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(producto.Id, result.Id);
        Assert.Equal("Mouse", result.Nombre);
    }

    [Fact]
    public async Task ObtenerActivoPorIdAsync_returns_null_for_inactive_product()
    {
        // Arrange
        var producto = Producto.Crear("Teclado", null, 30m, 3);
        producto.Desactivar();
        await _context.Productos.AddAsync(producto);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ObtenerActivoPorIdAsync(producto.Id);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AgregarAsync_persists_the_product()
    {
        // Arrange
        var producto = Producto.Crear("Monitor", "Monitor 24 pulgadas", 150m, 4);

        // Act
        await _repository.AgregarAsync(producto);

        // Assert
        Assert.True(producto.Id > 0);
        var persisted = await _context.Productos.AsNoTracking().SingleAsync(p => p.Id == producto.Id);
        Assert.Equal("Monitor", persisted.Nombre);
        Assert.True(persisted.Activo);
    }

    [Fact]
    public async Task ActualizarAsync_persists_changes()
    {
        // Arrange
        var producto = Producto.Crear("Silla", null, 100m, 2);
        await _context.Productos.AddAsync(producto);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var tracked = await _context.Productos.SingleAsync(p => p.Id == producto.Id);
        tracked.Actualizar("Silla ergonomica", "Silla con soporte lumbar", 120m, 6);

        // Act
        await _repository.ActualizarAsync(tracked);

        // Assert
        _context.ChangeTracker.Clear();
        var persisted = await _context.Productos.AsNoTracking().SingleAsync(p => p.Id == producto.Id);
        Assert.Equal("Silla ergonomica", persisted.Nombre);
        Assert.Equal("Silla con soporte lumbar", persisted.Descripcion);
        Assert.Equal(120m, persisted.Precio);
        Assert.Equal(6, persisted.Stock);
    }

    [Fact]
    public async Task ActualizarAsync_persists_soft_delete()
    {
        // Arrange
        var producto = Producto.Crear("Escritorio", null, 200m, 1);
        await _context.Productos.AddAsync(producto);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var tracked = await _context.Productos.SingleAsync(p => p.Id == producto.Id);
        tracked.Desactivar();

        // Act
        await _repository.ActualizarAsync(tracked);
        var activos = await _repository.ListarAsync(incluirInactivos: false);

        // Assert
        Assert.Empty(activos);
        _context.ChangeTracker.Clear();
        var persisted = await _context.Productos.AsNoTracking().SingleAsync(p => p.Id == producto.Id);
        Assert.False(persisted.Activo);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
