using FluentValidation;
using FluentValidation.Results;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Validation;
using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Auth;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token, DateTime ExpiraEn, string Nombre, string Email, string Rol);

public record CambiarPasswordRequest(string PasswordActual, string PasswordNueva);

public record PerfilDto(int Id, string Nombre, string Email, string Rol);

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("El correo no tiene un formato válido.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}

public class CambiarPasswordRequestValidator : AbstractValidator<CambiarPasswordRequest>
{
    public CambiarPasswordRequestValidator()
    {
        RuleFor(x => x.PasswordActual).NotEmpty().WithMessage("Escribe tu contraseña actual.");

        RuleFor(x => x.PasswordNueva).ReglasDePassword();

        RuleFor(x => x.PasswordNueva)
            .NotEqual(x => x.PasswordActual)
            .WithMessage("La nueva contraseña debe ser distinta de la actual.");
    }
}

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<PerfilDto> ObtenerPerfilAsync(int usuarioId, CancellationToken ct = default);
    Task CambiarPasswordAsync(int usuarioId, CambiarPasswordRequest request, CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<CambiarPasswordRequest> _cambiarValidator;

    public AuthService(IAppDbContext db, IPasswordHasher hasher, IJwtTokenService jwt,
        IValidator<LoginRequest> loginValidator, IValidator<CambiarPasswordRequest> cambiarValidator)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _loginValidator = loginValidator;
        _cambiarValidator = cambiarValidator;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await _loginValidator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Mismo mensaje para "no existe", "inactivo" y "clave incorrecta":
        // así no revelamos qué correos están registrados.
        if (usuario is null || !usuario.Activo || !_hasher.Verify(request.Password, usuario.PasswordHash))
            throw new UnauthorizedAccessException("Correo o contraseña incorrectos.");

        var (token, expira) = _jwt.Generar(usuario);

        return new LoginResponse(token, expira, usuario.NombreCompleto, usuario.Email, usuario.Rol.ToString());
    }

    public async Task<PerfilDto> ObtenerPerfilAsync(int usuarioId, CancellationToken ct = default)
    {
        var usuario = await _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId, ct)
            ?? throw new NotFoundException(nameof(Usuario), usuarioId);

        return new PerfilDto(usuario.Id, usuario.NombreCompleto, usuario.Email, usuario.Rol.ToString());
    }

    public async Task CambiarPasswordAsync(int usuarioId, CambiarPasswordRequest request, CancellationToken ct = default)
    {
        await _cambiarValidator.ValidateAndThrowAsync(request, ct);

        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, ct)
            ?? throw new NotFoundException(nameof(Usuario), usuarioId);

        if (!_hasher.Verify(request.PasswordActual, usuario.PasswordHash))
            throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(CambiarPasswordRequest.PasswordActual), "La contraseña actual no es correcta.")
            });

        usuario.EstablecerPassword(_hasher.Hash(request.PasswordNueva));
        await _db.SaveChangesAsync(ct);
    }
}
