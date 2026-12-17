using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GestionOperativa.Infrastructure.Persistence;

public static class DbInitializer
{
    /// <summary>
    /// Crea la base de datos y las tablas si no existen y carga los datos iniciales.
    /// Con Database:UseMigrations=true usa las migraciones de EF Core en lugar de EnsureCreated.
    /// </summary>
    public static async Task InicializarAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var db = sp.GetRequiredService<AppDbContext>();

        try
        {
            var usarMigraciones = string.Equals(
                config["Database:UseMigrations"], "true", StringComparison.OrdinalIgnoreCase);

            if (usarMigraciones) await db.Database.MigrateAsync();
            else await db.Database.EnsureCreatedAsync();

            await DbSeeder.SeedAsync(sp, config);
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex,
                "No se pudo inicializar la base de datos. Verifica que SQL Server esté encendido " +
                "y que la cadena de conexión de appsettings.json sea correcta.");
            throw;
        }
    }
}
