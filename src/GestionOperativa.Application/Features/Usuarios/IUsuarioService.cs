namespace GestionOperativa.Application.Features.Usuarios;

public interface IUsuarioService
{
    Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default);
    Task<UsuarioDto> CrearAsync(CrearUsuarioRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, int usuarioActualId, CancellationToken ct = default);
}