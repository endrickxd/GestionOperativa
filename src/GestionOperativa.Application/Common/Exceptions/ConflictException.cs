namespace GestionOperativa.Application.Common.Exceptions;

public class ConflictException : Exception
{
    public ConflictException(string mensaje) : base(mensaje) { }
}