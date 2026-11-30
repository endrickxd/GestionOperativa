using GestionOperativa.Domain.Common;

namespace GestionOperativa.Domain.Entities;

public class Cliente : BaseEntity
{
    public string Nombre { get; private set; } = string.Empty;
    public string Identificacion { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Telefono { get; private set; }

    private Cliente() { }

    public Cliente(string nombre, string identificacion, string? email = null, string? telefono = null)
    {
        Nombre = nombre.Trim();
        Identificacion = identificacion.Trim();
        Email = email;
        Telefono = telefono;
    }

    public void Actualizar(string nombre, string? email, string? telefono)
    {
        Nombre = nombre.Trim();
        Email = email;
        Telefono = telefono;
    }
}