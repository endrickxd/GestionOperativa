using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Productos;

public class ProductoService : IProductoService
{
    private readonly IAppDbContext _db;
    private readonly IValidator<CrearProductoRequest> _crearValidator;
    private readonly IValidator<ActualizarProductoRequest> _actualizarValidator;

    public ProductoService(IAppDbContext db,
        IValidator<CrearProductoRequest> crearValidator,
        IValidator<ActualizarProductoRequest> actualizarValidator)
    {
        _db = db;
        _crearValidator = crearValidator;
        _actualizarValidator = actualizarValidator;
    }

    public async Task<PagedResult<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina, 1, 100);

        var query = _db.Productos.AsNoTracking().Where(p => p.Activo);

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(p => p.Nombre.Contains(texto) || p.Codigo.Contains(texto));
        }

        // BajoMinimo es una propiedad calculada e ignorada por EF,
        // por eso aquí se escribe la condición completa para que se traduzca a SQL.
        if (filtro.SoloBajoMinimo)
            query = query.Where(p => p.StockActual <= p.StockMinimo);

        var total = await query.CountAsync(ct);

        var entidades = await query
            .OrderBy(p => p.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        return new PagedResult<ProductoDto>(entidades.Select(p => p.ToDto()).ToList(), total, pagina, tamano);
    }

    public async Task<ProductoDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var producto = await _db.Productos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new NotFoundException(nameof(Producto), id);

        return producto.ToDto();
    }

    public async Task<ProductoDto> CrearAsync(CrearProductoRequest request, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(request, ct);

        var codigo = request.Codigo.Trim().ToUpperInvariant();
        if (await _db.Productos.AnyAsync(p => p.Codigo == codigo, ct))
            throw new ConflictException($"Ya existe un producto con el código '{codigo}'.");

        // El stock inicial es 0: el stock solo cambia mediante movimientos (Fase 5).
        var producto = new Producto(codigo, request.Nombre, request.PrecioVenta,
                                    request.StockMinimo, request.Descripcion);

        _db.Productos.Add(producto);
        await _db.SaveChangesAsync(ct);

        return producto.ToDto();
    }

    public async Task<ProductoDto> ActualizarAsync(int id, ActualizarProductoRequest request, CancellationToken ct = default)
    {
        await _actualizarValidator.ValidateAndThrowAsync(request, ct);

        var producto = await _db.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new NotFoundException(nameof(Producto), id);

        producto.Actualizar(request.Nombre, request.PrecioVenta, request.StockMinimo, request.Descripcion);
        await _db.SaveChangesAsync(ct);

        return producto.ToDto();
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var producto = await _db.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new NotFoundException(nameof(Producto), id);

        producto.Desactivar();
        await _db.SaveChangesAsync(ct);
    }
}