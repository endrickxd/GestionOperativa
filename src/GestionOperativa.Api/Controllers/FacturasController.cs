using GestionOperativa.Api.Security;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Application.Features.Facturas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // todos los roles pueden consultar
public class FacturasController : ControllerBase
{
    private readonly IFacturaService _service;

    public FacturasController(IFacturaService service) => _service = service;

    [HttpGet("configuracion")]
    public ActionResult<FacturaConfigDto> Configuracion() => Ok(_service.ObtenerConfiguracion());

    [HttpGet]
    public async Task<ActionResult<PagedResult<FacturaResumenDto>>> Listar(
        [FromQuery] FacturaFiltro filtro, CancellationToken ct)
        => Ok(await _service.ListarAsync(filtro, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FacturaDto>> Obtener(int id, CancellationToken ct)
        => Ok(await _service.ObtenerAsync(id, ct));

    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> Pdf(int id, CancellationToken ct)
    {
        var (contenido, nombre) = await _service.GenerarPdfAsync(id, ct);
        return File(contenido, "application/pdf", nombre);
    }

    [HttpPost]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<FacturaDto>> Crear(CrearFacturaRequest request, CancellationToken ct)
    {
        var dto = await _service.CrearAsync(request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(Obtener), new { id = dto.Id }, dto);
    }

    [HttpPost("{id:int}/anular")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Anular(int id, AnularFacturaRequest request, CancellationToken ct)
    {
        await _service.AnularAsync(id, request, User.GetUserId(), ct);
        return NoContent();
    }
}
