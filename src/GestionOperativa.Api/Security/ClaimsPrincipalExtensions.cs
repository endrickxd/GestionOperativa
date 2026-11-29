using System.Security.Claims;

namespace GestionOperativa.Api.Security;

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