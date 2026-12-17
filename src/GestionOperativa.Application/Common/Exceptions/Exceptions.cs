namespace GestionOperativa.Application.Common.Exceptions;

/// <summary>El recurso solicitado no existe (404).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string entidad, object id)
        : base($"{entidad} con id '{id}' no fue encontrado.") { }
}

/// <summary>La operación choca con el estado actual de los datos (409).</summary>
public class ConflictException : Exception
{
    public ConflictException(string mensaje) : base(mensaje) { }
}
