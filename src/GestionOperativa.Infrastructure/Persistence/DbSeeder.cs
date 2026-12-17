using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Features.Facturas;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionOperativa.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher>();
        var opciones = services.GetRequiredService<FacturacionOptions>();

        var demo = string.Equals(config["Seed:DatosDemo"], "true", StringComparison.OrdinalIgnoreCase);

        // 1) Usuarios iniciales (solo si la tabla está vacía)
        if (!await db.Usuarios.AnyAsync())
        {
            var claveAdmin = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(claveAdmin) || claveAdmin.Length < 8)
                claveAdmin = "Admin123*";

            db.Usuarios.Add(new Usuario("Administrador del sistema", "admin@gestion.com",
                hasher.Hash(claveAdmin), RolUsuario.Administrador));

            if (demo)
            {
                db.Usuarios.Add(new Usuario("Operador demo", "operador@gestion.com",
                    hasher.Hash("Operador123*"), RolUsuario.Operador));
                db.Usuarios.Add(new Usuario("Auditor demo", "auditor@gestion.com",
                    hasher.Hash("Auditor123*"), RolUsuario.Auditor));
            }

            await db.SaveChangesAsync();
        }

        // 2) Catálogo, clientes y ventas de ejemplo (solo en modo demo y con la base vacía)
        if (demo && !await db.Productos.AnyAsync())
            await SembrarDatosDemoAsync(db, opciones.PorcentajeIva);
    }

    private static async Task SembrarDatosDemoAsync(AppDbContext db, decimal iva)
    {
        var admin = await db.Usuarios.FirstAsync(u => u.Rol == RolUsuario.Administrador);
        var operador = await db.Usuarios.FirstOrDefaultAsync(u => u.Rol == RolUsuario.Operador) ?? admin;

        var catalogo = new (string Codigo, string Nombre, TipoItem Tipo, string Unidad, decimal Precio, int Minimo, int Stock)[]
        {
            ("ARR-001", "Arroz blanco 1 kg",      TipoItem.Producto, "kg",      1.25m, 20, 140),
            ("ACE-001", "Aceite vegetal 1 L",     TipoItem.Producto, "litro",   3.80m, 15, 90),
            ("AZU-001", "Azúcar 1 kg",            TipoItem.Producto, "kg",      1.10m, 20, 120),
            ("HAR-001", "Harina de trigo 1 kg",   TipoItem.Producto, "kg",      1.40m, 15, 80),
            ("LEC-001", "Leche entera 1 L",       TipoItem.Producto, "litro",   1.15m, 30, 150),
            ("CAF-001", "Café molido 250 g",      TipoItem.Producto, "unidad",  4.50m, 10, 40),
            ("PAS-001", "Pasta espagueti 500 g",  TipoItem.Producto, "unidad",  0.95m, 25, 110),
            ("ATU-001", "Atún en lata 170 g",     TipoItem.Producto, "unidad",  1.75m, 20, 70),
            ("JAB-001", "Jabón de baño",          TipoItem.Producto, "unidad",  0.80m, 20, 45),
            ("DET-001", "Detergente en polvo 1 kg", TipoItem.Producto, "kg",    2.90m, 12, 60),
            ("BOL-001", "Bolsas plásticas (paquete)", TipoItem.Insumo, "paquete", 0m,   10, 100),
            ("ETI-001", "Etiquetas adhesivas",    TipoItem.Insumo,   "rollo",   0m,     5, 30),
            ("CAJ-001", "Cajas de cartón",        TipoItem.Insumo,   "unidad",  0m,    20, 150),
        };

        var productos = catalogo
            .Select(c => new Producto(c.Codigo, c.Nombre, c.Tipo, c.Unidad, c.Precio, c.Minimo))
            .ToList();

        var clientes = new List<Cliente>
        {
            new("Consumidor final", "CF-0000", null, null),
            new("María Pérez", "0912345678", "maria.perez@correo.com", "0991234567"),
            new("Supermercado El Ahorro", "1790012345001", "compras@elahorro.com", "022345678"),
            new("Carlos Gómez", "0923456789", "carlos.gomez@correo.com", "0987654321"),
            new("Tienda La Esquina", "1791234567001", null, "0976543210"),
            new("Ana Torres", "0934567890", "ana.torres@correo.com", null),
        };

        db.Productos.AddRange(productos);
        db.Clientes.AddRange(clientes);
        await db.SaveChangesAsync(); // necesario para obtener los Id

        var rnd = new Random(2026);
        var hoyUtc = DateTime.UtcNow;

        // Inventario inicial, hace 30 días
        var fechaInicial = hoyUtc.Date.AddDays(-30).AddHours(15);
        for (var i = 0; i < productos.Count; i++)
        {
            var cantidad = catalogo[i].Stock;
            if (cantidad <= 0) continue;

            productos[i].AumentarStock(cantidad);
            AgregarMovimiento(db, new MovimientoInventario(
                productos[i].Id, TipoMovimiento.Entrada, cantidad, productos[i].StockActual,
                admin.Id, "Inventario inicial"), fechaInicial);
        }

        // Ventas repartidas en los últimos 29 días, de la más antigua a la más reciente
        var vendibles = productos.Where(p => p.Tipo == TipoItem.Producto).ToList();
        var numero = 0;

        for (var dia = 29; dia >= 0; dia--)
        {
            var facturasDelDia = dia == 0 ? rnd.Next(1, 4) : rnd.Next(0, 4);

            for (var k = 0; k < facturasDelDia; k++)
            {
                var fecha = hoyUtc.Date.AddDays(-dia).AddHours(rnd.Next(13, 23)).AddMinutes(rnd.Next(0, 60));
                if (fecha > hoyUtc) fecha = hoyUtc.AddMinutes(-rnd.Next(5, 120));

                var cliente = clientes[rnd.Next(clientes.Count)];
                var vendedor = rnd.Next(3) == 0 ? admin : operador;
                var textoNumero = $"F-{numero + 1:D6}";

                var factura = new Factura(textoNumero, cliente.Id, vendedor.Id, iva);
                var movimientos = new List<MovimientoInventario>();

                var elegidos = vendibles.OrderBy(_ => rnd.Next()).Take(rnd.Next(1, 4)).ToList();
                foreach (var producto in elegidos)
                {
                    var cantidad = rnd.Next(1, 6);
                    if (producto.StockActual < cantidad) continue;

                    factura.AgregarDetalle(producto, cantidad);
                    movimientos.Add(new MovimientoInventario(
                        producto.Id, TipoMovimiento.Salida, -cantidad, producto.StockActual,
                        vendedor.Id, $"Venta {textoNumero}"));
                }

                if (factura.Detalles.Count == 0) continue;

                numero++;
                db.Facturas.Add(factura);
                db.Entry(factura).Property(f => f.CreadoEn).CurrentValue = fecha;

                foreach (var movimiento in movimientos)
                    AgregarMovimiento(db, movimiento, fecha);
            }
        }

        // Dos situaciones para que el tablero muestre alertas: un producto bajo mínimo y uno agotado
        var cafe = productos.First(p => p.Codigo == "CAF-001");
        var mermaCafe = Math.Max(0, cafe.StockActual - 3);
        if (mermaCafe > 0)
        {
            cafe.DisminuirStock(mermaCafe);
            AgregarMovimiento(db, new MovimientoInventario(
                cafe.Id, TipoMovimiento.Salida, -mermaCafe, cafe.StockActual,
                admin.Id, "Merma por vencimiento"), hoyUtc.AddDays(-1));
        }

        var atun = productos.First(p => p.Codigo == "ATU-001");
        if (atun.StockActual > 0)
        {
            var cantidadAtun = atun.StockActual;
            atun.DisminuirStock(cantidadAtun);
            AgregarMovimiento(db, new MovimientoInventario(
                atun.Id, TipoMovimiento.Salida, -cantidadAtun, atun.StockActual,
                admin.Id, "Venta mayorista"), hoyUtc.AddHours(-6));
        }

        await db.SaveChangesAsync();
    }

    private static void AgregarMovimiento(AppDbContext db, MovimientoInventario movimiento, DateTime fecha)
    {
        db.Movimientos.Add(movimiento);
        db.Entry(movimiento).Property(m => m.CreadoEn).CurrentValue = fecha;
    }
}
