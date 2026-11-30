using GestionOperativa.Application.Common.Models;

namespace GestionOperativa.Application.Features.Inventario;

public interface IInventarioService
{
    Task<MovimientoDto> RegistrarEntradaAsync(MovimientoRequest request, int usuarioId, CancellationToken ct = default);
    Task<MovimientoDto> RegistrarSalidaAsync(MovimientoRequest request, int usuarioId, CancellationToken ct = default);
    Task<MovimientoDto> AjustarAsync(AjusteRequest request, int usuarioId, CancellationToken ct = default);
    Task<PagedResult<MovimientoDto>> ListarMovimientosAsync(MovimientoFiltro filtro, CancellationToken ct = default);
    Task<IReadOnlyList<AlertaStockDto>> ObtenerAlertasAsync(CancellationToken ct = default);
}