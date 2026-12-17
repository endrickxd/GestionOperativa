using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Application.Common.Utils;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Facturas;

public record LineaFacturaRequest(int ProductoId, int Cantidad);

public record CrearFacturaRequest(int ClienteId, List<LineaFacturaRequest> Lineas);

public record AnularFacturaRequest(string Motivo);

public record DetalleFacturaDto(
    int ProductoId, string NombreProducto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record FacturaDto(
    int Id, string Numero, DateTime Fecha,
    int ClienteId, string ClienteNombre, string ClienteIdentificacion,
    string Vendedor, decimal PorcentajeIva,
    decimal Subtotal, decimal Iva, decimal Total,
    bool Anulada, string? MotivoAnulacion,
    IReadOnlyList<DetalleFacturaDto> Detalles);

public record FacturaResumenDto(
    int Id, string Numero, DateTime Fecha, string Cliente,
    decimal Subtotal, decimal Iva, decimal Total, bool Anulada);

public record FacturaFiltro(
    string? Buscar = null, int? ClienteId = null,
    DateTime? Desde = null, DateTime? Hasta = null,
    bool? Anulada = null, int Pagina = 1, int TamanoPagina = 10);

public record FacturaConfigDto(decimal PorcentajeIva);

/// <summary>Configuración de facturación (se lee de appsettings en la capa de infraestructura).</summary>
public class FacturacionOptions
{
    public decimal PorcentajeIva { get; set; } = 15m;
}

public class LineaFacturaRequestValidator : AbstractValidator<LineaFacturaRequest>
{
    public LineaFacturaRequestValidator()
    {
        RuleFor(x => x.ProductoId).GreaterThan(0).WithMessage("Selecciona un producto.");
        RuleFor(x => x.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.")
            .LessThanOrEqualTo(10_000).WithMessage("La cantidad es demasiado alta.");
    }
}

public class CrearFacturaRequestValidator : AbstractValidator<CrearFacturaRequest>
{
    public CrearFacturaRequestValidator()
    {
        RuleFor(x => x.ClienteId).GreaterThan(0).WithMessage("Selecciona un cliente.");

        RuleFor(x => x.Lineas)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("La factura debe tener al menos un producto.")
            .NotEmpty().WithMessage("La factura debe tener al menos un producto.")
            .Must(l => l.Count <= 100).WithMessage("Una factura no puede tener más de 100 líneas.")
            .Must(l => l.Select(x => x.ProductoId).Distinct().Count() == l.Count)
            .WithMessage("No repitas el mismo producto en varias líneas; suma las cantidades.");

        RuleForEach(x => x.Lineas).SetValidator(new LineaFacturaRequestValidator());
    }
}

public class AnularFacturaRequestValidator : AbstractValidator<AnularFacturaRequest>
{
    public AnularFacturaRequestValidator()
    {
        RuleFor(x => x.Motivo)
            .NotEmpty().WithMessage("El motivo de la anulación es obligatorio.")
            .MaximumLength(200).WithMessage("El motivo no puede superar 200 caracteres.");
    }
}

/// <summary>La interfaz vive en Application; QuestPDF se implementa en Infrastructure.</summary>
public interface IFacturaPdfGenerator
{
    byte[] Generar(FacturaDto factura);
}

public interface IFacturaService
{
    FacturaConfigDto ObtenerConfiguracion();
    Task<FacturaDto> CrearAsync(CrearFacturaRequest request, int usuarioId, CancellationToken ct = default);
    Task<FacturaDto> ObtenerAsync(int id, CancellationToken ct = default);
    Task<PagedResult<FacturaResumenDto>> ListarAsync(FacturaFiltro filtro, CancellationToken ct = default);
    Task AnularAsync(int id, AnularFacturaRequest request, int usuarioId, CancellationToken ct = default);
    Task<(byte[] Contenido, string NombreArchivo)> GenerarPdfAsync(int id, CancellationToken ct = default);
}

public class FacturaService : IFacturaService
{
    private readonly IAppDbContext _db;
    private readonly FacturacionOptions _opciones;
    private readonly IValidator<CrearFacturaRequest> _crearValidator;
    private readonly IValidator<AnularFacturaRequest> _anularValidator;
    private readonly IFacturaPdfGenerator _pdf;

    public FacturaService(IAppDbContext db, FacturacionOptions opciones,
        IValidator<CrearFacturaRequest> crearValidator,
        IValidator<AnularFacturaRequest> anularValidator,
        IFacturaPdfGenerator pdf)
    {
        _db = db;
        _opciones = opciones;
        _crearValidator = crearValidator;
        _anularValidator = anularValidator;
        _pdf = pdf;
    }

    public FacturaConfigDto ObtenerConfiguracion() => new(_opciones.PorcentajeIva);

    public async Task<FacturaDto> CrearAsync(CrearFacturaRequest request, int usuarioId, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(request, ct);

        var cliente = await _db.Clientes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.ClienteId && c.Activo, ct)
            ?? throw new NotFoundException(nameof(Cliente), request.ClienteId);

        // Carga todos los productos de una vez (una sola consulta)
        var ids = request.Lineas.Select(l => l.ProductoId).ToList();
        var productos = await _db.Productos
            .Where(p => ids.Contains(p.Id) && p.Activo)
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var id in ids)
            if (!productos.ContainsKey(id))
                throw new NotFoundException(nameof(Producto), id);

        var numero = await SiguienteNumeroAsync(ct);
        var factura = new Factura(numero, cliente.Id, usuarioId, _opciones.PorcentajeIva);

        foreach (var linea in request.Lineas)
        {
            var producto = productos[linea.ProductoId];

            // Descuenta stock; si no alcanza, el dominio lanza DomainException (409)
            factura.AgregarDetalle(producto, linea.Cantidad);

            _db.Movimientos.Add(new MovimientoInventario(
                producto.Id, TipoMovimiento.Salida, -linea.Cantidad,
                producto.StockActual, usuarioId, $"Venta {numero}"));
        }

        _db.Facturas.Add(factura);
        await GuardarAsync(ct);   // factura + detalles + movimientos + stock, en una sola transacción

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

        var desde = FechaUtil.InicioDiaUtc(filtro.Desde);
        if (desde.HasValue)
            query = query.Where(f => f.CreadoEn >= desde.Value);

        var hasta = FechaUtil.FinDiaExclusivoUtc(filtro.Hasta);
        if (hasta.HasValue)
            query = query.Where(f => f.CreadoEn < hasta.Value);

        var total = await query.CountAsync(ct);

        // Subtotal, Iva y Total son propiedades calculadas (EF las ignora):
        // el subtotal se suma en SQL y el IVA se calcula en memoria.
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
            var iva = Factura.CalcularIva(f.Subtotal, f.PorcentajeIva);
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

        factura.Anular(request.Motivo);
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
        f.Subtotal, f.Iva, f.Total,
        f.Anulada, f.MotivoAnulacion,
        f.Detalles.Select(d => new DetalleFacturaDto(
            d.ProductoId, d.NombreProducto, d.Cantidad, d.PrecioUnitario, d.Subtotal)).ToList());
}
