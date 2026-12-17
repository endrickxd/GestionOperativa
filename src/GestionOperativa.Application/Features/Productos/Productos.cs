using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Productos;

public record ProductoDto(
    int Id, string Codigo, string Nombre, string? Descripcion, string Tipo, string Unidad,
    decimal PrecioVenta, int StockActual, int StockMinimo, bool BajoMinimo, bool Activo);

public record CrearProductoRequest(
    string Codigo, string Nombre, string? Descripcion, TipoItem Tipo, string Unidad,
    decimal PrecioVenta, int StockMinimo);

public record ActualizarProductoRequest(
    string Nombre, string? Descripcion, TipoItem Tipo, string Unidad,
    decimal PrecioVenta, int StockMinimo);

public record ProductoFiltro(
    string? Buscar = null, TipoItem? Tipo = null, bool SoloBajoMinimo = false,
    int Pagina = 1, int TamanoPagina = 10);

public static class ProductoMappings
{
    public static ProductoDto ToDto(this Producto p) => new(
        p.Id, p.Codigo, p.Nombre, p.Descripcion, p.Tipo.ToString(), p.Unidad,
        p.PrecioVenta, p.StockActual, p.StockMinimo, p.BajoMinimo, p.Activo);
}

public class CrearProductoRequestValidator : AbstractValidator<CrearProductoRequest>
{
    public CrearProductoRequestValidator()
    {
        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .MaximumLength(30).WithMessage("El código no puede superar 30 caracteres.")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("El código solo admite letras, números y guiones.");

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede superar 500 caracteres.");

        RuleFor(x => x.Tipo).IsInEnum().WithMessage("El tipo no es válido.");

        RuleFor(x => x.Unidad)
            .NotEmpty().WithMessage("La unidad de medida es obligatoria.")
            .MaximumLength(20).WithMessage("La unidad no puede superar 20 caracteres.");

        RuleFor(x => x.PrecioVenta)
            .GreaterThanOrEqualTo(0).WithMessage("El precio no puede ser negativo.")
            .LessThan(1_000_000).WithMessage("El precio es demasiado alto.");

        // Lo que se vende debe tener precio; un insumo puede tener precio 0
        RuleFor(x => x.PrecioVenta)
            .GreaterThan(0).WithMessage("Un producto a la venta debe tener un precio mayor a cero.")
            .When(x => x.Tipo == TipoItem.Producto);

        RuleFor(x => x.StockMinimo)
            .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.")
            .LessThanOrEqualTo(1_000_000).WithMessage("El stock mínimo es demasiado alto.");
    }
}

public class ActualizarProductoRequestValidator : AbstractValidator<ActualizarProductoRequest>
{
    public ActualizarProductoRequestValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede superar 500 caracteres.");

        RuleFor(x => x.Tipo).IsInEnum().WithMessage("El tipo no es válido.");

        RuleFor(x => x.Unidad)
            .NotEmpty().WithMessage("La unidad de medida es obligatoria.")
            .MaximumLength(20).WithMessage("La unidad no puede superar 20 caracteres.");

        RuleFor(x => x.PrecioVenta)
            .GreaterThanOrEqualTo(0).WithMessage("El precio no puede ser negativo.")
            .LessThan(1_000_000).WithMessage("El precio es demasiado alto.");

        RuleFor(x => x.PrecioVenta)
            .GreaterThan(0).WithMessage("Un producto a la venta debe tener un precio mayor a cero.")
            .When(x => x.Tipo == TipoItem.Producto);

        RuleFor(x => x.StockMinimo)
            .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.")
            .LessThanOrEqualTo(1_000_000).WithMessage("El stock mínimo es demasiado alto.");
    }
}

public interface IProductoService
{
    Task<PagedResult<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken ct = default);
    Task<ProductoDto> ObtenerAsync(int id, CancellationToken ct = default);
    Task<ProductoDto> CrearAsync(CrearProductoRequest request, CancellationToken ct = default);
    Task<ProductoDto> ActualizarAsync(int id, ActualizarProductoRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}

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

        if (filtro.Tipo.HasValue)
            query = query.Where(p => p.Tipo == filtro.Tipo.Value);

        // BajoMinimo es una propiedad calculada que EF ignora:
        // la condición se repite completa para que se traduzca a SQL.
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

        // El stock inicial es 0: el stock solo cambia mediante movimientos de inventario.
        var producto = new Producto(codigo, request.Nombre, request.Tipo, request.Unidad,
                                    request.PrecioVenta, request.StockMinimo, request.Descripcion);

        _db.Productos.Add(producto);
        await _db.SaveChangesAsync(ct);

        return producto.ToDto();
    }

    public async Task<ProductoDto> ActualizarAsync(int id, ActualizarProductoRequest request, CancellationToken ct = default)
    {
        await _actualizarValidator.ValidateAndThrowAsync(request, ct);

        var producto = await _db.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new NotFoundException(nameof(Producto), id);

        producto.Actualizar(request.Nombre, request.Tipo, request.Unidad,
                            request.PrecioVenta, request.StockMinimo, request.Descripcion);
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
