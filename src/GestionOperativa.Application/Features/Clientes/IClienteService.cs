using GestionOperativa.Application.Common.Models;

namespace GestionOperativa.Application.Features.Clientes;

public interface IClienteService
{
    Task<PagedResult<ClienteDto>> ListarAsync(string? buscar, int pagina, int tamano, CancellationToken ct = default);
    Task<ClienteDto> ObtenerAsync(int id, CancellationToken ct = default);
    Task<ClienteDto> CrearAsync(CrearClienteRequest request, CancellationToken ct = default);
    Task<ClienteDto> ActualizarAsync(int id, ActualizarClienteRequest request, CancellationToken ct = default);
}