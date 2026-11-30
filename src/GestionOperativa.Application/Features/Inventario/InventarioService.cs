using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Inventario;

public class InventarioService : IInventarioService
{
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

        var query = from m in _db.Movimientos.AsNoTracking()
                    join u in _db.Usuarios.AsNoTracking() on m.UsuarioId equals u.Id
                    select new { m, Usuario = u.NombreCompleto };

        if (filtro.ProductoId.HasValue)
            query = query.Where(x => x.m.ProductoId == filtro.ProductoId.Value);

        if (filtro.Tipo.HasValue)
            query = query.Where(x => x.m.Tipo == filtro.Tipo.Value);

        if (filtro.Desde.HasValue)
            query = query.Where(x => x.m.CreadoEn >= filtro.Desde.Value.Date);

        if (filtro.Hasta.HasValue)   // el día "hasta" se incluye completo
            query = query.Where(x => x.m.CreadoEn < filtro.Hasta.Value.Date.AddDays(1));

        var total = await query.CountAsync(ct);

        var filas = await query
            .OrderByDescending(x => x.m.CreadoEn)
            .ThenByDescending(x => x.m.Id)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(x => new
            {
                x.m.Id,
                x.m.ProductoId,
                Codigo = x.m.Producto!.Codigo,
                Nombre = x.m.Producto.Nombre,
                x.m.Tipo,
                x.m.Cantidad,
                x.m.StockResultante,
                x.m.Motivo,
                x.Usuario,
                x.m.CreadoEn
            })
            .ToListAsync(ct);

        // El enum se convierte a texto en memoria, no en SQL
        var items = filas.Select(f => new MovimientoDto(
            f.Id, f.ProductoId, f.Codigo, f.Nombre, f.Tipo.ToString(),
            f.Cantidad, f.StockResultante, f.Motivo, f.Usuario, f.CreadoEn)).ToList();

        return new PagedResult<MovimientoDto>(items, total, pagina, tamano);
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
        var f = await (from m in _db.Movimientos.AsNoTracking()
                       join u in _db.Usuarios.AsNoTracking() on m.UsuarioId equals u.Id
                       where m.Id == movimientoId
                       select new
                       {
                           m.Id,
                           m.ProductoId,
                           Codigo = m.Producto!.Codigo,
                           Nombre = m.Producto.Nombre,
                           m.Tipo,
                           m.Cantidad,
                           m.StockResultante,
                           m.Motivo,
                           Usuario = u.NombreCompleto,
                           m.CreadoEn
                       }).FirstAsync(ct);

        return new MovimientoDto(f.Id, f.ProductoId, f.Codigo, f.Nombre, f.Tipo.ToString(),
            f.Cantidad, f.StockResultante, f.Motivo, f.Usuario, f.CreadoEn);
    }
}