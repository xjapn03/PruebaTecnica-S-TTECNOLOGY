using FluentValidation;
using PruebaTecnica.Application.DTOs;

namespace PruebaTecnica.Application.Validators;

public sealed class ProductoRequestValidator : AbstractValidator<IProductoRequest>
{
    public ProductoRequestValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio")
            .MaximumLength(100).WithMessage("El nombre no puede superar 100 caracteres");

        RuleFor(x => x.Precio)
            .GreaterThan(0).WithMessage("El precio debe ser mayor que 0");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo");
    }
}
