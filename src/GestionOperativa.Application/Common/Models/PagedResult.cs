namespace GestionOperativa.Application.Common.Models;

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Pagina, int TamanoPagina)
{
    public int TotalPaginas => (int)Math.Ceiling(Total / (double)TamanoPagina);
}