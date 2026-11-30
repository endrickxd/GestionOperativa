namespace GestionOperativa.Application.Features.Auth;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token, DateTime ExpiraEn, string Nombre, string Email, string Rol);