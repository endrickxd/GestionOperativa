using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Application.Features.Usuarios;

public record UsuarioDto(int Id, string NombreCompleto, string Email, string Rol, bool Activo);

public record CrearUsuarioRequest(string NombreCompleto, string Email, string Password, RolUsuario Rol);