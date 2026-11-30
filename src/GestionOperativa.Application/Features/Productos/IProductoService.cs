using GestionOperativa.Application.Common.Models;

namespace GestionOperativa.Application.Features.Productos;

public interface IProductoService
{
    Task<PagedResult<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken ct = default);
    Task<ProductoDto> ObtenerAsync(int id, CancellationToken ct = default);
    Task<ProductoDto> CrearAsync(CrearProductoRequest request, CancellationToken ct = default);
    Task<ProductoDto> ActualizarAsync(int id, ActualizarProductoRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}