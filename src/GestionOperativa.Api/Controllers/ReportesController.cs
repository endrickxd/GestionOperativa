using GestionOperativa.Api.Security;
using GestionOperativa.Application.Features.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportesController : ControllerBase
{
    private readonly IReporteService _service;

    public ReportesController(IReporteService service) => _service = service;

    // Resumen de la pantalla de inicio: lo ven todos los roles
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> Dashboard(CancellationToken ct)
        => Ok(await _service.ObtenerDashboardAsync(ct));

    [HttpGet("ventas")]
    [Authorize(Roles = Roles.AdminYAuditor)]
    public async Task<ActionResult<VentasReporteDto>> Ventas(
        [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken ct)
        => Ok(await _service.VentasAsync(desde, hasta, ct));

    [HttpGet("ventas/csv")]
    [Authorize(Roles = Roles.AdminYAuditor)]
    public async Task<IActionResult> VentasCsv(
        [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken ct)
    {
        var contenido = await _service.VentasCsvAsync(desde, hasta, ct);
        return File(contenido, "text/csv; charset=utf-8", $"ventas_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }

    [HttpGet("stock-valorizado")]
    [Authorize(Roles = Roles.AdminYAuditor)]
    public async Task<ActionResult<StockValorizadoDto>> StockValorizado(CancellationToken ct)
        => Ok(await _service.StockValorizadoAsync(ct));

    [HttpGet("stock-valorizado/csv")]
    [Authorize(Roles = Roles.AdminYAuditor)]
    public async Task<IActionResult> StockValorizadoCsv(CancellationToken ct)
    {
        var contenido = await _service.StockValorizadoCsvAsync(ct);
        return File(contenido, "text/csv; charset=utf-8", $"stock_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }

    [HttpGet("top-productos")]
    [Authorize(Roles = Roles.AdminYAuditor)]
    public async Task<ActionResult<IReadOnlyList<TopProductoDto>>> TopProductos(
        [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] int top = 10,
        CancellationToken ct = default)
        => Ok(await _service.TopProductosAsync(desde, hasta, top, ct));
}
