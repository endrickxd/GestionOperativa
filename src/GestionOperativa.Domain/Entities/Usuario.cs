using GestionOperativa.Domain.Common;
using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Domain.Entities;

public class Usuario : BaseEntity
{
    public string NombreCompleto { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public RolUsuario Rol { get; private set; }
    public bool Activo { get; private set; } = true;

    private Usuario() { } // requerido por EF Core

    public Usuario(string nombreCompleto, string email, string passwordHash, RolUsuario rol)
    {
        NombreCompleto = nombreCompleto.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Rol = rol;
    }

    public void ActualizarDatos(string nombreCompleto, RolUsuario rol)
    {
        NombreCompleto = nombreCompleto.Trim();
        Rol = rol;
    }

    public void EstablecerPassword(string passwordHash) => PasswordHash = passwordHash;

    public void Activar() => Activo = true;
    public void Desactivar() => Activo = false;
}
