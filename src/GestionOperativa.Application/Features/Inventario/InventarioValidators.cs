using FluentValidation;

namespace GestionOperativa.Application.Features.Inventario;

public class MovimientoRequestValidator : AbstractValidator<MovimientoRequest>
{
    public MovimientoRequestValidator()
    {
        RuleFor(x => x.ProductoId)
            .GreaterThan(0).WithMessage("Selecciona un producto.");

        RuleFor(x => x.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.")
            .LessThanOrEqualTo(100_000).WithMessage("La cantidad es demasiado alta.");

        RuleFor(x => x.Motivo)
            .MaximumLength(300).WithMessage("El motivo no puede superar 300 caracteres.");
    }
}

public class AjusteRequestValidator : AbstractValidator<AjusteRequest>
{
    public AjusteRequestValidator()
    {
        RuleFor(x => x.ProductoId)
            .GreaterThan(0).WithMessage("Selecciona un producto.");

        RuleFor(x => x.NuevoStock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo.")
            .LessThanOrEqualTo(1_000_000).WithMessage("El stock es demasiado alto.");

        RuleFor(x => x.Motivo)
            .NotEmpty().WithMessage("El motivo es obligatorio en un ajuste.")
            .MaximumLength(300).WithMessage("El motivo no puede superar 300 caracteres.");
    }
}