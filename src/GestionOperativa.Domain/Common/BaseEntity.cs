namespace GestionOperativa.Domain.Common;

public abstract class BaseEntity
{
    public int Id { get; protected set; }
    public DateTime CreadoEn { get; protected set; } = DateTime.UtcNow;
}
