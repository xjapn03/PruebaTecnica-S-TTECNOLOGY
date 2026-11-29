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

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede superar 500 caracteres");

        RuleFor(x => x.Precio)
            .GreaterThan(0).WithMessage("El precio debe ser mayor que 0")
            .Must(HaveAtMostTwoDecimals).WithMessage("El precio no puede tener más de 2 decimales")
            .Must(BeWithinDecimal18And2Range).WithMessage("El precio está fuera del rango permitido");

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo");
    }

    private static bool HaveAtMostTwoDecimals(decimal precio)
    {
        return decimal.Round(precio, 2) == precio;
    }

    private static bool BeWithinDecimal18And2Range(decimal precio)
    {
        return precio <= 9999999999999999.99m;
    }
}
