using FluentValidation;
using PruebaTecnica.Application.DTOs;
using PruebaTecnica.Application.Exceptions;
using PruebaTecnica.Application.Interfaces;
using PruebaTecnica.Domain.Entities;

namespace PruebaTecnica.Application.Services;

public sealed class ProductoService
{
    private readonly IProductoRepository _repository;
    private readonly IValidator<IProductoRequest> _validator;

    public ProductoService(IProductoRepository repository, IValidator<IProductoRequest> validator)
    {
        _repository = repository;
        _validator = validator;
    }

    public async Task<IReadOnlyList<ProductoDto>> ListarAsync(bool incluirInactivos = false, CancellationToken ct = default)
    {
        var productos = await _repository.ListarAsync(incluirInactivos, ct);
        return productos.Select(ProductoDto.FromEntity).ToList();
    }

    public async Task<ProductoDto> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        var producto = await ObtenerActivoAsync(id, ct);
        return ProductoDto.FromEntity(producto);
    }

    public async Task<ProductoDto> CrearAsync(CrearProductoRequest request, CancellationToken ct = default)
    {
        await ValidarAsync(request, ct);

        var producto = Producto.Crear(request.Nombre, request.Descripcion, request.Precio, request.Stock);
        await _repository.AgregarAsync(producto, ct);

        return ProductoDto.FromEntity(producto);
    }

    public async Task<ProductoDto> ActualizarAsync(int id, ActualizarProductoRequest request, CancellationToken ct = default)
    {
        await ValidarAsync(request, ct);

        var producto = await ObtenerActivoAsync(id, ct);
        producto.Actualizar(request.Nombre, request.Descripcion, request.Precio, request.Stock);
        await _repository.ActualizarAsync(producto, ct);

        return ProductoDto.FromEntity(producto);
    }

    public async Task EliminarAsync(int id, CancellationToken ct = default)
    {
        var producto = await ObtenerActivoAsync(id, ct);
        producto.Desactivar();
        await _repository.ActualizarAsync(producto, ct);
    }

    private async Task<Producto> ObtenerActivoAsync(int id, CancellationToken ct)
    {
        var producto = await _repository.ObtenerActivoPorIdAsync(id, ct);
        if (producto is null)
        {
            throw new NotFoundException($"No existe un producto activo con id {id}");
        }

        return producto;
    }

    private async Task ValidarAsync(IProductoRequest request, CancellationToken ct)
    {
        var result = await _validator.ValidateAsync(request, ct);
        if (!result.IsValid)
        {
            throw new RequestValidationException(result.Errors.Select(e => e.ErrorMessage).ToList());
        }
    }
}
