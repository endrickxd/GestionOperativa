using FluentValidation;

namespace GestionOperativa.Application.Common.Validation;

public static class PasswordRules
{
    /// <summary>Contraseña de 8 a 100 caracteres con mayúscula, minúscula y número.</summary>
    public static IRuleBuilderOptions<T, string> ReglasDePassword<T>(this IRuleBuilder<T, string> regla)
        => regla
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .MaximumLength(100).WithMessage("La contraseña no puede superar 100 caracteres.")
            .Matches("[A-Z]").WithMessage("Debe incluir al menos una mayúscula.")
            .Matches("[a-z]").WithMessage("Debe incluir al menos una minúscula.")
            .Matches("[0-9]").WithMessage("Debe incluir al menos un número.");
}
