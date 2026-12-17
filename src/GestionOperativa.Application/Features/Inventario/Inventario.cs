using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Application.Common.Utils;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Inventario;

// Para entradas y salidas
public record MovimientoRequest(int ProductoId, int Cantidad, string? Motivo);

// Para ajustes: NuevoStock es el stock REAL contado, no la diferencia
public record AjusteRequest(int ProductoId, int NuevoStock, string Motivo);

public record MovimientoDto(
    int Id, int ProductoId, string CodigoProducto, string NombreProducto,
    string Tipo, int Cantidad, int StockResultante, string? Motivo,
    string Usuario, DateTime Fecha);

public record MovimientoFiltro(
    int? ProductoId = null, TipoMovimiento? Tipo = null,
    DateTime? Desde = null, DateTime? Hasta = null,
    int Pagina = 1, int TamanoPagina = 20);

public record AlertaStockDto(
    int ProductoId, string Codigo, string Nombre,
    int StockActual, int StockMinimo, int Faltante, bool Agotado);

public class MovimientoRequestValidator : AbstractValidator<MovimientoRequest>
{
    public MovimientoRequestValidator()
    {
        RuleFor(x => x.ProductoId).GreaterThan(0).WithMessage("Selecciona un producto.");

        RuleFor(x => x.Cantidad)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.")
            .LessThanOrEqualTo(100_000).WithMessage("La cantidad es demasiado alta.");

        RuleFor(x => x.Motivo)
            .MaximumLength(300).WithMessage("El motivo no puede superar 300 caracteres.");
    }
}

public class AjusteRequestValidator : AbstractValidator<AjusteRequest>
{
    public AjusteRequestValidator()
    {
        RuleFor(x => x.ProductoId).GreaterThan(0).WithMessage("Selecciona un producto.");

        RuleFor(x => x.NuevoStock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock no puede ser negativo.")
            .LessThanOrEqualTo(1_000_000).WithMessage("El stock es demasiado alto.");

        RuleFor(x => x.Motivo)
            .NotEmpty().WithMessage("El motivo es obligatorio en un ajuste.")
            .MaximumLength(300).WithMessage("El motivo no puede superar 300 caracteres.");
    }
}

public interface IInventarioService
{
    Task<MovimientoDto> RegistrarEntradaAsync(MovimientoRequest request, int usuarioId, CancellationToken ct = default);
    Task<MovimientoDto> RegistrarSalidaAsync(MovimientoRequest request, int usuarioId, CancellationToken ct = default);
    Task<MovimientoDto> AjustarAsync(AjusteRequest request, int usuarioId, CancellationToken ct = default);
    Task<PagedResult<MovimientoDto>> ListarMovimientosAsync(MovimientoFiltro filtro, CancellationToken ct = default);
    Task<byte[]> ExportarMovimientosCsvAsync(MovimientoFiltro filtro, CancellationToken ct = default);
    Task<IReadOnlyList<AlertaStockDto>> ObtenerAlertasAsync(CancellationToken ct = default);
}

public class InventarioService : IInventarioService
{
    private const int MaximoFilasCsv = 10_000;

    private readonly IAppDbContext _db;
    private readonly IValidator<MovimientoRequest> _movimientoValidator;
    private readonly IValidator<AjusteRequest> _ajusteValidator;

    public InventarioService(IAppDbContext db,
        IValidator<MovimientoRequest> movimientoValidator,
        IValidator<AjusteRequest> ajusteValidator)
    {
        _db = db;
        _movimientoValidator = movimientoValidator;
        _ajusteValidator = ajusteValidator;
    }

    public Task<MovimientoDto> RegistrarEntradaAsync(MovimientoRequest request, int usuarioId, CancellationToken ct = default)
        => RegistrarAsync(request, usuarioId, TipoMovimiento.Entrada, ct);

    public Task<MovimientoDto> RegistrarSalidaAsync(MovimientoRequest request, int usuarioId, CancellationToken ct = default)
        => RegistrarAsync(request, usuarioId, TipoMovimiento.Salida, ct);

    private async Task<MovimientoDto> RegistrarAsync(
        MovimientoRequest request, int usuarioId, TipoMovimiento tipo, CancellationToken ct)
    {
        await _movimientoValidator.ValidateAndThrowAsync(request, ct);

        var producto = await ObtenerProductoActivoAsync(request.ProductoId, ct);

        // Las reglas (cantidad > 0, stock suficiente) las valida el dominio
        int variacion;
        if (tipo == TipoMovimiento.Entrada)
        {
            producto.AumentarStock(request.Cantidad);
            variacion = request.Cantidad;
        }
        else
        {
            producto.DisminuirStock(request.Cantidad);
            variacion = -request.Cantidad;
        }

        var movimiento = new MovimientoInventario(
            producto.Id, tipo, variacion, producto.StockActual, usuarioId, request.Motivo);

        _db.Movimientos.Add(movimiento);
        await GuardarAsync(ct);

        return await ObtenerDtoAsync(movimiento.Id, ct);
    }

    public async Task<MovimientoDto> AjustarAsync(AjusteRequest request, int usuarioId, CancellationToken ct = default)
    {
        await _ajusteValidator.ValidateAndThrowAsync(request, ct);

        var producto = await ObtenerProductoActivoAsync(request.ProductoId, ct);

        var anterior = producto.StockActual;
        if (request.NuevoStock == anterior)
            throw new ConflictException($"El stock ya es {anterior}; no hay nada que ajustar.");

        producto.AjustarStock(request.NuevoStock);

        var movimiento = new MovimientoInventario(
            producto.Id, TipoMovimiento.Ajuste, request.NuevoStock - anterior,
            producto.StockActual, usuarioId, request.Motivo);

        _db.Movimientos.Add(movimiento);
        await GuardarAsync(ct);

        return await ObtenerDtoAsync(movimiento.Id, ct);
    }

    public async Task<PagedResult<MovimientoDto>> ListarMovimientosAsync(MovimientoFiltro filtro, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina, 1, 100);

        var query = ConsultaMovimientos(filtro);
        var total = await query.CountAsync(ct);

        var filas = await query
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Id)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        return new PagedResult<MovimientoDto>(filas.Select(ToDto).ToList(), total, pagina, tamano);
    }

    public async Task<byte[]> ExportarMovimientosCsvAsync(MovimientoFiltro filtro, CancellationToken ct = default)
    {
        var filas = await ConsultaMovimientos(filtro)
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Id)
            .Take(MaximoFilasCsv)
            .ToListAsync(ct);

        return Csv.Generar(
            new[] { "Fecha", "Código", "Producto", "Tipo", "Cantidad", "Stock resultante", "Motivo", "Usuario" },
            filas.Select(f => (IEnumerable<object?>)new object?[]
            {
                f.Fecha, f.Codigo, f.Nombre, f.Tipo.ToString(), f.Cantidad, f.StockResultante, f.Motivo, f.Usuario
            }));
    }

    public async Task<IReadOnlyList<AlertaStockDto>> ObtenerAlertasAsync(CancellationToken ct = default)
    {
        var productos = await _db.Productos.AsNoTracking()
            .Where(p => p.Activo && p.StockActual <= p.StockMinimo)
            .OrderBy(p => p.StockActual - p.StockMinimo)   // los más críticos primero
            .ThenBy(p => p.Nombre)
            .ToListAsync(ct);

        return productos.Select(p => new AlertaStockDto(
            p.Id, p.Codigo, p.Nombre, p.StockActual, p.StockMinimo,
            p.StockMinimo - p.StockActual, p.StockActual == 0)).ToList();
    }

    // ---------- auxiliares ----------

    private sealed class MovimientoFila
    {
        public int Id { get; set; }
        public int ProductoId { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public TipoMovimiento Tipo { get; set; }
        public int Cantidad { get; set; }
        public int StockResultante { get; set; }
        public string? Motivo { get; set; }
        public string Usuario { get; set; } = "";
        public DateTime Fecha { get; set; }
    }

    private IQueryable<MovimientoFila> ConsultaMovimientos(MovimientoFiltro filtro)
    {
        var q = _db.Movimientos.AsNoTracking().AsQueryable();

        if (filtro.ProductoId.HasValue)
            q = q.Where(m => m.ProductoId == filtro.ProductoId.Value);

        if (filtro.Tipo.HasValue)
            q = q.Where(m => m.Tipo == filtro.Tipo.Value);

        var desde = FechaUtil.InicioDiaUtc(filtro.Desde);
        if (desde.HasValue)
            q = q.Where(m => m.CreadoEn >= desde.Value);

        var hasta = FechaUtil.FinDiaExclusivoUtc(filtro.Hasta);
        if (hasta.HasValue)
            q = q.Where(m => m.CreadoEn < hasta.Value);

        return from m in q
               join u in _db.Usuarios.AsNoTracking() on m.UsuarioId equals u.Id
               select new MovimientoFila
               {
                   Id = m.Id,
                   ProductoId = m.ProductoId,
                   Codigo = m.Producto!.Codigo,
                   Nombre = m.Producto.Nombre,
                   Tipo = m.Tipo,
                   Cantidad = m.Cantidad,
                   StockResultante = m.StockResultante,
                   Motivo = m.Motivo,
                   Usuario = u.NombreCompleto,
                   Fecha = m.CreadoEn
               };
    }

    private static MovimientoDto ToDto(MovimientoFila f) => new(
        f.Id, f.ProductoId, f.Codigo, f.Nombre, f.Tipo.ToString(),
        f.Cantidad, f.StockResultante, f.Motivo, f.Usuario, f.Fecha);

    private async Task<Producto> ObtenerProductoActivoAsync(int id, CancellationToken ct)
        => await _db.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
           ?? throw new NotFoundException(nameof(Producto), id);

    private async Task GuardarAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "El stock del producto fue modificado por otro usuario. Actualiza los datos e inténtalo de nuevo.");
        }
    }

    private async Task<MovimientoDto> ObtenerDtoAsync(int movimientoId, CancellationToken ct)
    {
        var fila = await ConsultaMovimientos(new MovimientoFiltro())
            .FirstAsync(x => x.Id == movimientoId, ct);
        return ToDto(fila);
    }
}
