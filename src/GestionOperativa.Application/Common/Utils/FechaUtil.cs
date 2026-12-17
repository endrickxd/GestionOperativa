namespace GestionOperativa.Application.Common.Utils;

/// <summary>
/// La base de datos guarda todo en UTC. Los filtros por fecha que llegan del usuario
/// ("2026-12-04") se interpretan como días en la zona horaria del servidor.
/// </summary>
public static class FechaUtil
{
    public static DateTime? InicioDiaUtc(DateTime? fecha)
        => fecha.HasValue
            ? DateTime.SpecifyKind(fecha.Value.Date, DateTimeKind.Local).ToUniversalTime()
            : null;

    /// <summary>Límite superior exclusivo: el día "hasta" se incluye completo.</summary>
    public static DateTime? FinDiaExclusivoUtc(DateTime? fecha)
        => fecha.HasValue
            ? DateTime.SpecifyKind(fecha.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime()
            : null;

    public static string AFechaTexto(DateTime fechaLocal) => fechaLocal.ToString("yyyy-MM-dd");
}
