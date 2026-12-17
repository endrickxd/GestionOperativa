using GestionOperativa.Api.Security;
using GestionOperativa.Application.Features.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Administrador)] // todo el controlador es solo para administradores
public class UsuariosController : ControllerBase
{
    private readonly IUsuarioService _service;

    public UsuariosController(IUsuarioService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioDto>>> Listar(CancellationToken ct)
        => Ok(await _service.ListarAsync(ct));

    [HttpPost]
    public async Task<ActionResult<UsuarioDto>> Crear(CrearUsuarioRequest request, CancellationToken ct)
    {
        var dto = await _service.CrearAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDto>> Actualizar(
        int id, ActualizarUsuarioRequest request, CancellationToken ct)
        => Ok(await _service.ActualizarAsync(id, request, User.GetUserId(), ct));

    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoRequest request, CancellationToken ct)
    {
        await _service.CambiarEstadoAsync(id, request.Activo, User.GetUserId(), ct);
        return NoContent();
    }

    [HttpPut("{id:int}/password")]
    public async Task<IActionResult> RestablecerPassword(
        int id, RestablecerPasswordRequest request, CancellationToken ct)
    {
        await _service.RestablecerPasswordAsync(id, request, ct);
        return NoContent();
    }
}
