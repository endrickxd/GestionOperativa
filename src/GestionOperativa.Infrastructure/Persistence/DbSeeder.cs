using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestionOperativa.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher>();

        if (await db.Usuarios.AnyAsync()) return;

        db.Usuarios.AddRange(
            new Usuario("Administrador del sistema", "admin@gestion.com", hasher.Hash("Admin123*"), RolUsuario.Administrador),
            new Usuario("Operador demo", "operador@gestion.com", hasher.Hash("Operador123*"), RolUsuario.Operador),
            new Usuario("Auditor demo", "auditor@gestion.com", hasher.Hash("Auditor123*"), RolUsuario.Auditor)
        );

        await db.SaveChangesAsync();
    }
}