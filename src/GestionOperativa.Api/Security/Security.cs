using System.Security.Claims;

namespace GestionOperativa.Api.Security;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Operador = "Operador";
    public const string Auditor = "Auditor";

    public const string AdminYOperador = Administrador + "," + Operador;
    public const string AdminYAuditor = Administrador + "," + Auditor;
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var valor = user.FindFirst("sub")?.Value;
        return int.TryParse(valor, out var id)
            ? id
            : throw new UnauthorizedAccessException("Token inválido.");
    }
}
