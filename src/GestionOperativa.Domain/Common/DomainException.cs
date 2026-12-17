namespace GestionOperativa.Domain.Common;

/// <summary>
/// Se lanza cuando se viola una regla de negocio (por ejemplo, stock insuficiente).
/// La API la traduce a una respuesta 409 con el mensaje para el usuario.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string mensaje) : base(mensaje) { }
}
