using FluentValidation;
using GestionOperativa.Application.Features.Auth;
using GestionOperativa.Application.Features.Clientes;
using GestionOperativa.Application.Features.Facturas;
using GestionOperativa.Application.Features.Inventario;
using GestionOperativa.Application.Features.Productos;
using GestionOperativa.Application.Features.Reportes;
using GestionOperativa.Application.Features.Usuarios;
using Microsoft.Extensions.DependencyInjection;

namespace GestionOperativa.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Registra automáticamente todos los AbstractValidator<T> del proyecto
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IProductoService, ProductoService>();
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<IInventarioService, InventarioService>();
        services.AddScoped<IFacturaService, FacturaService>();
        services.AddScoped<IReporteService, ReporteService>();

        return services;
    }
}
