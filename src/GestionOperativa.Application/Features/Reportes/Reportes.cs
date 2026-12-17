using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Utils;
using GestionOperativa.Application.Features.Facturas;
using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Reportes;

public record VentaDiariaDto(string Fecha, int Facturas, decimal Total);

public record TopProductoDto(string Nombre, int Cantidad, decimal Monto);

public record DashboardDto(
    decimal VentasHoy, int FacturasHoy,
    decimal VentasMes, int FacturasMes,
    int ProductosActivos, int ProductosEnAlerta, decimal ValorInventario,
    IReadOnlyList<VentaDiariaDto> VentasDiarias,
    IReadOnlyList<TopProductoDto> TopProductos,
    IReadOnlyList<FacturaResumenDto> UltimasFacturas);

public record VentasFilaDto(string Fecha, int Facturas, decimal Subtotal, decimal Iva, decimal Total);

public record VentasReporteDto(
    string Desde, string Hasta, IReadOnlyList<VentasFilaDto> Filas,
    int TotalFacturas, decimal TotalSubtotal, decimal TotalIva, decimal Total);

public record StockItemDto(
    int ProductoId, string Codigo, string Nombre, string Tipo, string Unidad,
    int StockActual, decimal PrecioVenta, decimal Valor);

public record StockValorizadoDto(IReadOnlyList<StockItemDto> Items, decimal ValorTotal, int UnidadesTotal);

public interface IReporteService
{
    Task<DashboardDto> ObtenerDashboardAsync(CancellationToken ct = default);
    Task<VentasReporteDto> VentasAsync(DateTime? desde, DateTime? hasta, CancellationToken ct = default);
    Task<byte[]> VentasCsvAsync(DateTime? desde, DateTime? hasta, CancellationToken ct = default);
    Task<StockValorizadoDto> StockValorizadoAsync(CancellationToken ct = default);
    Task<byte[]> StockValorizadoCsvAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TopProductoDto>> TopProductosAsync(DateTime? desde, DateTime? hasta, int top, CancellationToken ct = default);
}

public class ReporteService : IReporteService
{
    private readonly IAppDbContext _db;
    private readonly IFacturaService _facturas;

    public ReporteService(IAppDbContext db, IFacturaService facturas)
    {
        _db = db;
        _facturas = facturas;
    }

    private sealed record VentaFila(DateTime Fecha, decimal PorcentajeIva, decimal Subtotal)
    {
        public decimal Iva => Factura.CalcularIva(Subtotal, PorcentajeIva);
        public decimal Total => Subtotal + Iva;
    }

    // ---------- Dashboard ----------

    public async Task<DashboardDto> ObtenerDashboardAsync(CancellationToken ct = default)
    {
        var hoy = DateTime.Now.Date;
        var inicioHoyUtc = FechaUtil.InicioDiaUtc(hoy)!.Value;
        var inicioMesUtc = FechaUtil.InicioDiaUtc(new DateTime(hoy.Year, hoy.Month, 1))!.Value;
        var inicio30Utc = FechaUtil.InicioDiaUtc(hoy.AddDays(-29))!.Value;
        var desdeUtc = inicio30Utc < inicioMesUtc ? inicio30Utc : inicioMesUtc;

        var filas = await FilasVentasAsync(desdeUtc, null, ct);

        var hoyFilas = filas.Where(f => f.Fecha >= inicioHoyUtc).ToList();
        var mesFilas = filas.Where(f => f.Fecha >= inicioMesUtc).ToList();

        // Últimos 30 días, con ceros en los días sin ventas
        var porDia = filas
            .Where(f => f.Fecha >= inicio30Utc)
            .GroupBy(f => f.Fecha.ToLocalTime().Date)
            .ToDictionary(g => g.Key, g => (Facturas: g.Count(), Total: g.Sum(x => x.Total)));

        var diarias = Enumerable.Range(0, 30)
            .Select(i => hoy.AddDays(-29 + i))
            .Select(dia => porDia.TryGetValue(dia, out var v)
                ? new VentaDiariaDto(FechaUtil.AFechaTexto(dia), v.Facturas, v.Total)
                : new VentaDiariaDto(FechaUtil.AFechaTexto(dia), 0, 0m))
            .ToList();

        var productosActivos = await _db.Productos.CountAsync(p => p.Activo, ct);
        var productosEnAlerta = await _db.Productos.CountAsync(p => p.Activo && p.StockActual <= p.StockMinimo, ct);
        var valorInventario = await _db.Productos
            .Where(p => p.Activo)
            .SumAsync(p => p.StockActual * p.PrecioVenta, ct);

        var top = await TopProductosAsync(hoy.AddDays(-29), null, 5, ct);

        var ultimas = await _facturas.ListarAsync(new FacturaFiltro(Pagina: 1, TamanoPagina: 6), ct);

        return new DashboardDto(
            hoyFilas.Sum(f => f.Total), hoyFilas.Count,
            mesFilas.Sum(f => f.Total), mesFilas.Count,
            productosActivos, productosEnAlerta, valorInventario,
            diarias, top, ultimas.Items);
    }

    // ---------- Ventas por período ----------

    public async Task<VentasReporteDto> VentasAsync(DateTime? desde, DateTime? hasta, CancellationToken ct = default)
    {
        var (d, h) = NormalizarRango(desde, hasta);

        var filas = await FilasVentasAsync(
            FechaUtil.InicioDiaUtc(d)!.Value, FechaUtil.FinDiaExclusivoUtc(h), ct);

        var agrupadas = filas
            .GroupBy(f => f.Fecha.ToLocalTime().Date)
            .OrderBy(g => g.Key)
            .Select(g => new VentasFilaDto(
                FechaUtil.AFechaTexto(g.Key), g.Count(),
                g.Sum(x => x.Subtotal), g.Sum(x => x.Iva), g.Sum(x => x.Total)))
            .ToList();

        return new VentasReporteDto(
            FechaUtil.AFechaTexto(d), FechaUtil.AFechaTexto(h), agrupadas,
            agrupadas.Sum(x => x.Facturas), agrupadas.Sum(x => x.Subtotal),
            agrupadas.Sum(x => x.Iva), agrupadas.Sum(x => x.Total));
    }

    public async Task<byte[]> VentasCsvAsync(DateTime? desde, DateTime? hasta, CancellationToken ct = default)
    {
        var reporte = await VentasAsync(desde, hasta, ct);

        var filas = reporte.Filas
            .Select(f => (IEnumerable<object?>)new object?[] { f.Fecha, f.Facturas, f.Subtotal, f.Iva, f.Total })
            .ToList();

        filas.Add(new object?[] { "TOTAL", reporte.TotalFacturas, reporte.TotalSubtotal, reporte.TotalIva, reporte.Total });

        return Csv.Generar(new[] { "Fecha", "Facturas", "Subtotal", "IVA", "Total" }, filas);
    }

    // ---------- Stock valorizado ----------

    public async Task<StockValorizadoDto> StockValorizadoAsync(CancellationToken ct = default)
    {
        var productos = await _db.Productos.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .ToListAsync(ct);

        var items = productos.Select(p => new StockItemDto(
            p.Id, p.Codigo, p.Nombre, p.Tipo.ToString(), p.Unidad,
            p.StockActual, p.PrecioVenta, p.StockActual * p.PrecioVenta)).ToList();

        return new StockValorizadoDto(items, items.Sum(i => i.Valor), items.Sum(i => i.StockActual));
    }

    public async Task<byte[]> StockValorizadoCsvAsync(CancellationToken ct = default)
    {
        var reporte = await StockValorizadoAsync(ct);

        var filas = reporte.Items
            .Select(i => (IEnumerable<object?>)new object?[]
            {
                i.Codigo, i.Nombre, i.Tipo, i.Unidad, i.StockActual, i.PrecioVenta, i.Valor
            })
            .ToList();

        filas.Add(new object?[] { "TOTAL", "", "", "", reporte.UnidadesTotal, "", reporte.ValorTotal });

        return Csv.Generar(
            new[] { "Código", "Producto", "Tipo", "Unidad", "Stock", "Precio", "Valor" }, filas);
    }

    // ---------- Productos más vendidos ----------

    public async Task<IReadOnlyList<TopProductoDto>> TopProductosAsync(
        DateTime? desde, DateTime? hasta, int top, CancellationToken ct = default)
    {
        var (d, h) = NormalizarRango(desde, hasta);
        var desdeUtc = FechaUtil.InicioDiaUtc(d)!.Value;
        var hastaUtc = FechaUtil.FinDiaExclusivoUtc(h)!.Value;
        top = Math.Clamp(top, 1, 50);

        var filas = await _db.Facturas.AsNoTracking()
            .Where(f => !f.Anulada && f.CreadoEn >= desdeUtc && f.CreadoEn < hastaUtc)
            .SelectMany(f => f.Detalles)
            .GroupBy(x => new { x.ProductoId, x.NombreProducto })
            .Select(g => new
            {
                g.Key.NombreProducto,
                Cantidad = g.Sum(x => x.Cantidad),
                Monto = g.Sum(x => x.Cantidad * x.PrecioUnitario)
            })
            .OrderByDescending(x => x.Monto)
            .Take(top)
            .ToListAsync(ct);

        return filas.Select(f => new TopProductoDto(f.NombreProducto, f.Cantidad, f.Monto)).ToList();
    }

    // ---------- auxiliares ----------

    /// <summary>Si no se indica rango, se usa desde el día 1 del mes hasta hoy.</summary>
    private static (DateTime Desde, DateTime Hasta) NormalizarRango(DateTime? desde, DateTime? hasta)
    {
        var hoy = DateTime.Now.Date;
        var h = (hasta ?? hoy).Date;
        var d = (desde ?? new DateTime(hoy.Year, hoy.Month, 1)).Date;
        if (d > h) (d, h) = (h, d);
        return (d, h);
    }

    private async Task<List<VentaFila>> FilasVentasAsync(DateTime desdeUtc, DateTime? hastaUtcExclusivo, CancellationToken ct)
    {
        var query = _db.Facturas.AsNoTracking().Where(f => !f.Anulada && f.CreadoEn >= desdeUtc);

        if (hastaUtcExclusivo.HasValue)
            query = query.Where(f => f.CreadoEn < hastaUtcExclusivo.Value);

        var filas = await query
            .Select(f => new
            {
                f.CreadoEn,
                f.PorcentajeIva,
                Subtotal = f.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario)
            })
            .ToListAsync(ct);

        return filas.Select(f => new VentaFila(f.CreadoEn, f.PorcentajeIva, f.Subtotal)).ToList();
    }
}
