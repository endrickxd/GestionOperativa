using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Features.Facturas;
using GestionOperativa.Infrastructure.Persistence;
using GestionOperativa.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionOperativa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();   // <-- nueva
       
        services.AddSingleton<IFacturaPdfGenerator, FacturaPdfGenerator>();   // <-- nueva

        return services;
    }
}