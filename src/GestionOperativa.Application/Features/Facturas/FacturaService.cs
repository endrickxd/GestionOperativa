using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Facturas;

public class FacturaService : IFacturaService
{
    // Cámbialo por el porcentaje de IVA de tu país
    private const decimal PorcentajeIva = 15m;

    private readonly IAppDbContext _db;
    private readonly IValidator<CrearFacturaRequest> _crearValidator;
    private readonly IValidator<AnularFacturaRequest> _anularValidator;
    private readonly IFacturaPdfGenerator _pdf;

    public FacturaService(IAppDbContext db,
        IValidator<CrearFacturaRequest> crearValidator,
        IValidator<AnularFacturaRequest> anularValidator,
        IFacturaPdfGenerator pdf)
    {
        _db = db;
        _crearValidator = crearValidator;
        _anularValidator = anularValidator;
        _pdf = pdf;
    }

    public async Task<FacturaDto> CrearAsync(CrearFacturaRequest request, int usuarioId, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(request, ct);

        if (!await _db.Clientes.AnyAsync(c => c.Id == request.ClienteId, ct))
            throw new NotFoundException(nameof(Cliente), request.ClienteId);

        // Carga todos los productos de una vez (una sola consulta)
        var ids = request.Lineas.Select(l => l.ProductoId).ToList();
        var productos = await _db.Productos
            .Where(p => ids.Contains(p.Id) && p.Activo)
            .ToDictionaryAsync(p => p.Id, ct);

        var faltante = ids.FirstOrDefault(id => !productos.ContainsKey(id));
        if (faltante != 0)
            throw new NotFoundException(nameof(Producto), faltante);

        var numero = await SiguienteNumeroAsync(ct);
        var factura = new Factura(numero, request.ClienteId, usuarioId, PorcentajeIva);

        foreach (var linea in request.Lineas)
        {
            var producto = productos[linea.ProductoId];

            // Descuenta stock; si no alcanza, el dominio lanza InvalidOperationException (409)
            factura.AgregarDetalle(producto, linea.Cantidad);

            _db.Movimientos.Add(new MovimientoInventario(
                producto.Id, TipoMovimiento.Salida, -linea.Cantidad,
                producto.StockActual, usuarioId, $"Venta {numero}"));
        }

        _db.Facturas.Add(factura);
        await GuardarAsync(ct);   // factura + detalles + movimientos + stock, en una transacción

        return await ObtenerAsync(factura.Id, ct);
    }

    public async Task<FacturaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var factura = await _db.Facturas.AsNoTracking()
            .Include(f => f.Cliente)
            .Include(f => f.Detalles)
            .FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException(nameof(Factura), id);

        var vendedor = await _db.Usuarios.AsNoTracking()
            .Where(u => u.Id == factura.UsuarioId)
            .Select(u => u.NombreCompleto)
            .FirstOrDefaultAsync(ct) ?? "-";

        return ToDto(factura, vendedor);
    }

    public async Task<PagedResult<FacturaResumenDto>> ListarAsync(FacturaFiltro filtro, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina, 1, 100);

        var query = _db.Facturas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(f => f.Numero.Contains(texto) || f.Cliente!.Nombre.Contains(texto));
        }

        if (filtro.ClienteId.HasValue)
            query = query.Where(f => f.ClienteId == filtro.ClienteId.Value);

        if (filtro.Anulada.HasValue)
            query = query.Where(f => f.Anulada == filtro.Anulada.Value);

        if (filtro.Desde.HasValue)
            query = query.Where(f => f.CreadoEn >= filtro.Desde.Value.Date);

        if (filtro.Hasta.HasValue)
            query = query.Where(f => f.CreadoEn < filtro.Hasta.Value.Date.AddDays(1));

        var total = await query.CountAsync(ct);

        // Subtotal, Iva y Total son propiedades calculadas (EF las ignora),
        // así que el subtotal se suma en SQL y el IVA se calcula en memoria.
        var filas = await query
            .OrderByDescending(f => f.CreadoEn)
            .ThenByDescending(f => f.Id)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(f => new
            {
                f.Id,
                f.Numero,
                Fecha = f.CreadoEn,
                Cliente = f.Cliente!.Nombre,
                f.PorcentajeIva,
                Subtotal = f.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario),
                f.Anulada
            })
            .ToListAsync(ct);

        var items = filas.Select(f =>
        {
            var iva = Math.Round(f.Subtotal * f.PorcentajeIva / 100m, 2);
            return new FacturaResumenDto(f.Id, f.Numero, f.Fecha, f.Cliente,
                f.Subtotal, iva, f.Subtotal + iva, f.Anulada);
        }).ToList();

        return new PagedResult<FacturaResumenDto>(items, total, pagina, tamano);
    }

    public async Task AnularAsync(int id, AnularFacturaRequest request, int usuarioId, CancellationToken ct = default)
    {
        await _anularValidator.ValidateAndThrowAsync(request, ct);

        var factura = await _db.Facturas
            .Include(f => f.Detalles)
            .FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException(nameof(Factura), id);

        if (factura.Anulada)
            throw new ConflictException("La factura ya está anulada.");

        var ids = factura.Detalles.Select(d => d.ProductoId).ToList();
        var productos = await _db.Productos.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // Devuelve el stock línea por línea y deja el rastro en el historial
        foreach (var detalle in factura.Detalles)
        {
            var producto = productos[detalle.ProductoId];
            producto.AumentarStock(detalle.Cantidad);

            _db.Movimientos.Add(new MovimientoInventario(
                producto.Id, TipoMovimiento.Entrada, detalle.Cantidad, producto.StockActual,
                usuarioId, $"Anulación {factura.Numero}: {request.Motivo.Trim()}"));
        }

        factura.Anular();
        await GuardarAsync(ct);
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> GenerarPdfAsync(int id, CancellationToken ct = default)
    {
        var factura = await ObtenerAsync(id, ct);
        return (_pdf.Generar(factura), $"{factura.Numero}.pdf");
    }

    // ---------- auxiliares ----------

    private async Task<string> SiguienteNumeroAsync(CancellationToken ct)
    {
        var ultimo = await _db.Facturas.AsNoTracking()
            .OrderByDescending(f => f.Id)
            .Select(f => f.Numero)
            .FirstOrDefaultAsync(ct);

        var siguiente = 1;
        if (ultimo is not null && int.TryParse(ultimo.Replace("F-", ""), out var n))
            siguiente = n + 1;

        return $"F-{siguiente:D6}";
    }

    private async Task GuardarAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "El stock de un producto cambió mientras se procesaba la factura. Revisa los datos e inténtalo de nuevo.");
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_Facturas_Numero") == true)
        {
            throw new ConflictException("Otro usuario emitió una factura al mismo tiempo. Inténtalo de nuevo.");
        }
    }

    private static FacturaDto ToDto(Factura f, string vendedor) => new(
        f.Id, f.Numero, f.CreadoEn,
        f.ClienteId, f.Cliente!.Nombre, f.Cliente.Identificacion,
        vendedor, f.PorcentajeIva,
        f.Subtotal, f.Iva, f.Total, f.Anulada,
        f.Detalles.Select(d => new DetalleFacturaDto(
            d.ProductoId, d.NombreProducto, d.Cantidad, d.PrecioUnitario, d.Subtotal)).ToList());
}