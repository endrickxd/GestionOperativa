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

    private Usuario() { } 

    public Usuario(string nombreCompleto, string email, string passwordHash, RolUsuario rol)
    {
        NombreCompleto = nombreCompleto;
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Rol = rol;
    }

    public void Desactivar() => Activo = false;
    public void CambiarRol(RolUsuario rol) => Rol = rol;
}