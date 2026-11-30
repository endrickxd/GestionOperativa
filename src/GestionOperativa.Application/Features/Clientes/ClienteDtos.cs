namespace GestionOperativa.Application.Features.Clientes;

public record ClienteDto(int Id, string Nombre, string Identificacion, string? Email, string? Telefono);

public record CrearClienteRequest(string Nombre, string Identificacion, string? Email, string? Telefono);

public record ActualizarClienteRequest(string Nombre, string? Email, string? Telefono);