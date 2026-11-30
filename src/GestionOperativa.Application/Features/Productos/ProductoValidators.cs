using FluentValidation;

namespace GestionOperativa.Application.Features.Productos;

public class CrearProductoRequestValidator : AbstractValidator<CrearProductoRequest>
{
    public CrearProductoRequestValidator()
    {
        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .MaximumLength(30).WithMessage("El código no puede superar 30 caracteres.")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("El código solo admite letras, números y guiones.");

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede superar 500 caracteres.");

        RuleFor(x => x.PrecioVenta)
            .GreaterThan(0).WithMessage("El precio debe ser mayor a cero.")
            .LessThan(1_000_000).WithMessage("El precio es demasiado alto.");

        RuleFor(x => x.StockMinimo)
            .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.");
    }
}

public class ActualizarProductoRequestValidator : AbstractValidator<ActualizarProductoRequest>
{
    public ActualizarProductoRequestValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150);

        RuleFor(x => x.Descripcion).MaximumLength(500);

        RuleFor(x => x.PrecioVenta)
            .GreaterThan(0).WithMessage("El precio debe ser mayor a cero.");

        RuleFor(x => x.StockMinimo)
            .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.");
    }
}