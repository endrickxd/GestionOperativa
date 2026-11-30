using FluentValidation;
using GestionOperativa.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Auth;

public class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly IValidator<LoginRequest> _validator;

    public AuthService(IAppDbContext db, IPasswordHasher hasher,
                       IJwtTokenService jwt, IValidator<LoginRequest> validator)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _validator = validator;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (usuario is null || !usuario.Activo || !_hasher.Verify(request.Password, usuario.PasswordHash))
            throw new UnauthorizedAccessException("Credenciales inválidas.");

        var (token, expira) = _jwt.Generar(usuario);

        return new LoginResponse(token, expira, usuario.NombreCompleto, usuario.Email, usuario.Rol.ToString());
    }
}