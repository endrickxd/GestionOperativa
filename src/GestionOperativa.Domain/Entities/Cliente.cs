using GestionOperativa.Domain.Common;

namespace GestionOperativa.Domain.Entities;

public class Cliente : BaseEntity
{
    public string Nombre { get; private set; } = string.Empty;
    public string Identificacion { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Telefono { get; private set; }
    public bool Activo { get; private set; } = true;

    private Cliente() { }

    public Cliente(string nombre, string identificacion, string? email = null, string? telefono = null)
    {
        Nombre = nombre.Trim();
        Identificacion = identificacion.Trim();
        Email = Limpiar(email);
        Telefono = Limpiar(telefono);
    }

    public void Actualizar(string nombre, string? email, string? telefono)
    {
        Nombre = nombre.Trim();
        Email = Limpiar(email);
        Telefono = Limpiar(telefono);
    }

    public void Desactivar() => Activo = false;

    private static string? Limpiar(string? texto)
        => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
