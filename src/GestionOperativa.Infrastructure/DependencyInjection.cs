using System.Globalization;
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
        var conexion = config.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(conexion))
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'ConnectionStrings:DefaultConnection' en appsettings.json.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(conexion));

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IFacturaPdfGenerator, FacturaPdfGenerator>();

        services.AddSingleton(new FacturacionOptions { PorcentajeIva = LeerIva(config) });

        return services;
    }

    private static decimal LeerIva(IConfiguration config)
    {
        var texto = config["Facturacion:PorcentajeIva"];
        return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var iva)
               && iva >= 0 && iva <= 100
            ? iva
            : 15m;
    }
}
