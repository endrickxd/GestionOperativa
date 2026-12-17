using GestionOperativa.Api.Security;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Application.Features.Inventario;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // todos los roles pueden consultar
public class InventarioController : ControllerBase
{
    private readonly IInventarioService _service;

    public InventarioController(IInventarioService service) => _service = service;

    [HttpPost("entrada")]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<MovimientoDto>> Entrada(MovimientoRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created,
            await _service.RegistrarEntradaAsync(request, User.GetUserId(), ct));

    [HttpPost("salida")]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<MovimientoDto>> Salida(MovimientoRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created,
            await _service.RegistrarSalidaAsync(request, User.GetUserId(), ct));

    [HttpPost("ajuste")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<MovimientoDto>> Ajuste(AjusteRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created,
            await _service.AjustarAsync(request, User.GetUserId(), ct));

    [HttpGet("movimientos")]
    public async Task<ActionResult<PagedResult<MovimientoDto>>> Movimientos(
        [FromQuery] MovimientoFiltro filtro, CancellationToken ct)
        => Ok(await _service.ListarMovimientosAsync(filtro, ct));

    [HttpGet("movimientos/csv")]
    [Authorize(Roles = Roles.AdminYAuditor)]
    public async Task<IActionResult> MovimientosCsv([FromQuery] MovimientoFiltro filtro, CancellationToken ct)
    {
        var contenido = await _service.ExportarMovimientosCsvAsync(filtro, ct);
        return File(contenido, "text/csv; charset=utf-8", $"movimientos_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }

    [HttpGet("alertas")]
    public async Task<ActionResult<IReadOnlyList<AlertaStockDto>>> Alertas(CancellationToken ct)
        => Ok(await _service.ObtenerAlertasAsync(ct));
}
