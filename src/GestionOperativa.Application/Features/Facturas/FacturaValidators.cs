using FluentValidation;

namespace GestionOperativa.Application.Features.Facturas;

public class LineaFacturaRequestValidator : AbstractValidator<LineaFacturaRequest>
{
    public LineaFacturaRequestValidator()
    {
        RuleFor(x => x.ProductoId).GreaterThan(0).WithMessage("Selecciona un producto.");
        RuleFor(x => x.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.")
            .LessThanOrEqualTo(10_000).WithMessage("La cantidad es demasiado alta.");
    }
}

public class CrearFacturaRequestValidator : AbstractValidator<CrearFacturaRequest>
{
    public CrearFacturaRequestValidator()
    {
        RuleFor(x => x.ClienteId).GreaterThan(0).WithMessage("Selecciona un cliente.");

        RuleFor(x => x.Lineas)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La factura debe tener al menos un producto.")
            .Must(l => l.Count <= 100).WithMessage("Una factura no puede tener más de 100 líneas.")
            .Must(l => l.Select(x => x.ProductoId).Distinct().Count() == l.Count)
            .WithMessage("No repitas el mismo producto en varias líneas; suma las cantidades.");

        RuleForEach(x => x.Lineas).SetValidator(new LineaFacturaRequestValidator());
    }
}

public class AnularFacturaRequestValidator : AbstractValidator<AnularFacturaRequest>
{
    public AnularFacturaRequestValidator()
    {
        RuleFor(x => x.Motivo)
            .NotEmpty().WithMessage("El motivo de la anulación es obligatorio.")
            .MaximumLength(200).WithMessage("El motivo no puede superar 200 caracteres.");
    }
}