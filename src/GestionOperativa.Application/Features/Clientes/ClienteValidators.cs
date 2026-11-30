using FluentValidation;

namespace GestionOperativa.Application.Features.Clientes;

public class CrearClienteRequestValidator : AbstractValidator<CrearClienteRequest>
{
    public CrearClienteRequestValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150);

        RuleFor(x => x.Identificacion)
            .NotEmpty().WithMessage("La identificación es obligatoria.")
            .MaximumLength(20)
            .Matches("^[A-Za-z0-9-]+$").WithMessage("La identificación solo admite letras, números y guiones.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("El correo no tiene un formato válido.")
            .MaximumLength(150)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Telefono)
            .Matches(@"^[0-9+\-\s]{7,20}$").WithMessage("El teléfono no es válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefono));
    }
}

public class ActualizarClienteRequestValidator : AbstractValidator<ActualizarClienteRequest>
{
    public ActualizarClienteRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().WithMessage("El nombre es obligatorio.").MaximumLength(150);

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("El correo no tiene un formato válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Telefono)
            .Matches(@"^[0-9+\-\s]{7,20}$").WithMessage("El teléfono no es válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefono));
    }
}