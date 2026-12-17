using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Validation;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Usuarios;

public record UsuarioDto(int Id, string NombreCompleto, string Email, string Rol, bool Activo, DateTime CreadoEn);

public record CrearUsuarioRequest(string NombreCompleto, string Email, string Password, RolUsuario Rol);

public record ActualizarUsuarioRequest(string NombreCompleto, RolUsuario Rol);

public record CambiarEstadoRequest(bool Activo);

public record RestablecerPasswordRequest(string PasswordNueva);

public class CrearUsuarioRequestValidator : AbstractValidator<CrearUsuarioRequest>
{
    public CrearUsuarioRequestValidator()
    {
        RuleFor(x => x.NombreCompleto)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("El correo no tiene un formato válido.")
            .MaximumLength(150).WithMessage("El correo no puede superar 150 caracteres.");

        RuleFor(x => x.Password).ReglasDePassword();

        RuleFor(x => x.Rol).IsInEnum().WithMessage("El rol no es válido.");
    }
}

public class ActualizarUsuarioRequestValidator : AbstractValidator<ActualizarUsuarioRequest>
{
    public ActualizarUsuarioRequestValidator()
    {
        RuleFor(x => x.NombreCompleto)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Rol).IsInEnum().WithMessage("El rol no es válido.");
    }
}

public class RestablecerPasswordRequestValidator : AbstractValidator<RestablecerPasswordRequest>
{
    public RestablecerPasswordRequestValidator()
    {
        RuleFor(x => x.PasswordNueva).ReglasDePassword();
    }
}

public interface IUsuarioService
{
    Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default);
    Task<UsuarioDto> CrearAsync(CrearUsuarioRequest request, CancellationToken ct = default);
    Task<UsuarioDto> ActualizarAsync(int id, ActualizarUsuarioRequest request, int usuarioActualId, CancellationToken ct = default);
    Task CambiarEstadoAsync(int id, bool activo, int usuarioActualId, CancellationToken ct = default);
    Task RestablecerPasswordAsync(int id, RestablecerPasswordRequest request, CancellationToken ct = default);
}

public class UsuarioService : IUsuarioService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IValidator<CrearUsuarioRequest> _crearValidator;
    private readonly IValidator<ActualizarUsuarioRequest> _actualizarValidator;
    private readonly IValidator<RestablecerPasswordRequest> _passwordValidator;

    public UsuarioService(IAppDbContext db, IPasswordHasher hasher,
        IValidator<CrearUsuarioRequest> crearValidator,
        IValidator<ActualizarUsuarioRequest> actualizarValidator,
        IValidator<RestablecerPasswordRequest> passwordValidator)
    {
        _db = db;
        _hasher = hasher;
        _crearValidator = crearValidator;
        _actualizarValidator = actualizarValidator;
        _passwordValidator = passwordValidator;
    }

    private static UsuarioDto ToDto(Usuario u)
        => new(u.Id, u.NombreCompleto, u.Email, u.Rol.ToString(), u.Activo, u.CreadoEn);

    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default)
    {
        var usuarios = await _db.Usuarios.AsNoTracking().OrderBy(u => u.NombreCompleto).ToListAsync(ct);
        return usuarios.Select(ToDto).ToList();
    }

    public async Task<UsuarioDto> CrearAsync(CrearUsuarioRequest request, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException($"Ya existe un usuario con el correo '{email}'.");

        var usuario = new Usuario(request.NombreCompleto, email, _hasher.Hash(request.Password), request.Rol);
        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync(ct);

        return ToDto(usuario);
    }

    public async Task<UsuarioDto> ActualizarAsync(int id, ActualizarUsuarioRequest request,
                                                  int usuarioActualId, CancellationToken ct = default)
    {
        await _actualizarValidator.ValidateAndThrowAsync(request, ct);

        var usuario = await ObtenerAsync(id, ct);

        // Evita que el último administrador se quite el rol a sí mismo y bloquee el sistema
        if (id == usuarioActualId && request.Rol != usuario.Rol)
            throw new ConflictException("No puedes cambiar tu propio rol.");

        usuario.ActualizarDatos(request.NombreCompleto, request.Rol);
        await _db.SaveChangesAsync(ct);

        return ToDto(usuario);
    }

    public async Task CambiarEstadoAsync(int id, bool activo, int usuarioActualId, CancellationToken ct = default)
    {
        if (id == usuarioActualId && !activo)
            throw new ConflictException("No puedes desactivar tu propia cuenta.");

        var usuario = await ObtenerAsync(id, ct);

        if (activo) usuario.Activar();
        else usuario.Desactivar();

        await _db.SaveChangesAsync(ct);
    }

    public async Task RestablecerPasswordAsync(int id, RestablecerPasswordRequest request, CancellationToken ct = default)
    {
        await _passwordValidator.ValidateAndThrowAsync(request, ct);

        var usuario = await ObtenerAsync(id, ct);
        usuario.EstablecerPassword(_hasher.Hash(request.PasswordNueva));
        await _db.SaveChangesAsync(ct);
    }

    private async Task<Usuario> ObtenerAsync(int id, CancellationToken ct)
        => await _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct)
           ?? throw new NotFoundException(nameof(Usuario), id);
}
