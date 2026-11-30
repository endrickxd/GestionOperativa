using FluentValidation;

namespace GestionOperativa.Application.Features.Usuarios;

public class CrearUsuarioRequestValidator : AbstractValidator<CrearUsuarioRequest>
{
    public CrearUsuarioRequestValidator()
    {
        RuleFor(x => x.NombreCompleto)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("El correo no tiene un formato válido.")
            .MaximumLength(150);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .Matches("[A-Z]").WithMessage("Debe incluir al menos una mayúscula.")
            .Matches("[a-z]").WithMessage("Debe incluir al menos una minúscula.")
            .Matches("[0-9]").WithMessage("Debe incluir al menos un número.");

        RuleFor(x => x.Rol)
            .IsInEnum().WithMessage("El rol no es válido.");
    }
}