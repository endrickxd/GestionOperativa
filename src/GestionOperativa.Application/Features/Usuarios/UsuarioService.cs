using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Usuarios;

public class UsuarioService : IUsuarioService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IValidator<CrearUsuarioRequest> _validator;

    public UsuarioService(IAppDbContext db, IPasswordHasher hasher, IValidator<CrearUsuarioRequest> validator)
    {
        _db = db;
        _hasher = hasher;
        _validator = validator;
    }

    private static UsuarioDto ToDto(Usuario u) => new(u.Id, u.NombreCompleto, u.Email, u.Rol.ToString(), u.Activo);

    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default)
    {
        var usuarios = await _db.Usuarios.AsNoTracking().OrderBy(u => u.NombreCompleto).ToListAsync(ct);
        return usuarios.Select(ToDto).ToList();
    }

    public async Task<UsuarioDto> CrearAsync(CrearUsuarioRequest request, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException($"Ya existe un usuario con el correo '{email}'.");

        var usuario = new Usuario(request.NombreCompleto, email, _hasher.Hash(request.Password), request.Rol);
        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync(ct);

        return ToDto(usuario);
    }

    public async Task DesactivarAsync(int id, int usuarioActualId, CancellationToken ct = default)
    {
        if (id == usuarioActualId)
            throw new ConflictException("No puedes desactivar tu propia cuenta.");

        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException(nameof(Usuario), id);

        usuario.Desactivar();
        await _db.SaveChangesAsync(ct);
    }
}