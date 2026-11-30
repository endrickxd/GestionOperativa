using GestionOperativa.Application.Common.Models;

namespace GestionOperativa.Application.Features.Facturas;

public interface IFacturaService
{
    Task<FacturaDto> CrearAsync(CrearFacturaRequest request, int usuarioId, CancellationToken ct = default);
    Task<FacturaDto> ObtenerAsync(int id, CancellationToken ct = default);
    Task<PagedResult<FacturaResumenDto>> ListarAsync(FacturaFiltro filtro, CancellationToken ct = default);
    Task AnularAsync(int id, AnularFacturaRequest request, int usuarioId, CancellationToken ct = default);
    Task<(byte[] Contenido, string NombreArchivo)> GenerarPdfAsync(int id, CancellationToken ct = default);
}