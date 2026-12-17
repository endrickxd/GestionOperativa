using GestionOperativa.Api.Security;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Application.Features.Productos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // cualquier usuario autenticado puede consultar
public class ProductosController : ControllerBase
{
    private readonly IProductoService _service;

    public ProductosController(IProductoService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductoDto>>> Listar(
        [FromQuery] ProductoFiltro filtro, CancellationToken ct)
        => Ok(await _service.ListarAsync(filtro, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductoDto>> Obtener(int id, CancellationToken ct)
        => Ok(await _service.ObtenerAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<ProductoDto>> Crear(CrearProductoRequest request, CancellationToken ct)
    {
        var dto = await _service.CrearAsync(request, ct);
        return CreatedAtAction(nameof(Obtener), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<ProductoDto>> Actualizar(
        int id, ActualizarProductoRequest request, CancellationToken ct)
        => Ok(await _service.ActualizarAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        await _service.DesactivarAsync(id, ct);
        return NoContent();
    }
}
