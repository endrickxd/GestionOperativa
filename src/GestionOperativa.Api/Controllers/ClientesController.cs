using GestionOperativa.Api.Security;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Application.Features.Clientes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ClientesController : ControllerBase
{
    private readonly IClienteService _service;

    public ClientesController(IClienteService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<ClienteDto>>> Listar(
        [FromQuery] string? buscar, [FromQuery] int pagina = 1, [FromQuery] int tamano = 10,
        CancellationToken ct = default)
        => Ok(await _service.ListarAsync(buscar, pagina, tamano, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClienteDto>> Obtener(int id, CancellationToken ct)
        => Ok(await _service.ObtenerAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<ClienteDto>> Crear(CrearClienteRequest request, CancellationToken ct)
    {
        var dto = await _service.CrearAsync(request, ct);
        return CreatedAtAction(nameof(Obtener), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.AdminYOperador)]
    public async Task<ActionResult<ClienteDto>> Actualizar(
        int id, ActualizarClienteRequest request, CancellationToken ct)
        => Ok(await _service.ActualizarAsync(id, request, ct));
}