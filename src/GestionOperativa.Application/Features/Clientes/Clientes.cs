using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Clientes;

public record ClienteDto(int Id, string Nombre, string Identificacion, string? Email, string? Telefono);

public record CrearClienteRequest(string Nombre, string Identificacion, string? Email, string? Telefono);

public record ActualizarClienteRequest(string Nombre, string? Email, string? Telefono);

public record ClienteFiltro(string? Buscar = null, int Pagina = 1, int TamanoPagina = 10);

public class CrearClienteRequestValidator : AbstractValidator<CrearClienteRequest>
{
    public CrearClienteRequestValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Identificacion)
            .NotEmpty().WithMessage("La identificación es obligatoria.")
            .MaximumLength(20).WithMessage("La identificación no puede superar 20 caracteres.")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("La identificación solo admite letras, números y guiones.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("El correo no tiene un formato válido.")
            .MaximumLength(150).WithMessage("El correo no puede superar 150 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Telefono)
            .Matches(@"^[0-9+\-\s()]{7,20}$").WithMessage("El teléfono no es válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefono));
    }
}

public class ActualizarClienteRequestValidator : AbstractValidator<ActualizarClienteRequest>
{
    public ActualizarClienteRequestValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar 150 caracteres.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("El correo no tiene un formato válido.")
            .MaximumLength(150).WithMessage("El correo no puede superar 150 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Telefono)
            .Matches(@"^[0-9+\-\s()]{7,20}$").WithMessage("El teléfono no es válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefono));
    }
}

public interface IClienteService
{
    Task<PagedResult<ClienteDto>> ListarAsync(ClienteFiltro filtro, CancellationToken ct = default);
    Task<ClienteDto> ObtenerAsync(int id, CancellationToken ct = default);
    Task<ClienteDto> CrearAsync(CrearClienteRequest request, CancellationToken ct = default);
    Task<ClienteDto> ActualizarAsync(int id, ActualizarClienteRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}

public class ClienteService : IClienteService
{
    private readonly IAppDbContext _db;
    private readonly IValidator<CrearClienteRequest> _crearValidator;
    private readonly IValidator<ActualizarClienteRequest> _actualizarValidator;

    public ClienteService(IAppDbContext db,
        IValidator<CrearClienteRequest> crearValidator,
        IValidator<ActualizarClienteRequest> actualizarValidator)
    {
        _db = db;
        _crearValidator = crearValidator;
        _actualizarValidator = actualizarValidator;
    }

    private static ClienteDto ToDto(Cliente c) => new(c.Id, c.Nombre, c.Identificacion, c.Email, c.Telefono);

    public async Task<PagedResult<ClienteDto>> ListarAsync(ClienteFiltro filtro, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina, 1, 100);

        var query = _db.Clientes.AsNoTracking().Where(c => c.Activo);

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(c => c.Nombre.Contains(texto) || c.Identificacion.Contains(texto));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Nombre)
            .Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);

        return new PagedResult<ClienteDto>(items.Select(ToDto).ToList(), total, pagina, tamano);
    }

    public async Task<ClienteDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.Activo, ct)
            ?? throw new NotFoundException(nameof(Cliente), id);
        return ToDto(cliente);
    }

    public async Task<ClienteDto> CrearAsync(CrearClienteRequest request, CancellationToken ct = default)
    {
        await _crearValidator.ValidateAndThrowAsync(request, ct);

        var identificacion = request.Identificacion.Trim();
        if (await _db.Clientes.AnyAsync(c => c.Identificacion == identificacion, ct))
            throw new ConflictException($"Ya existe un cliente con la identificación '{identificacion}'.");

        var cliente = new Cliente(request.Nombre, identificacion, request.Email, request.Telefono);
        _db.Clientes.Add(cliente);
        await _db.SaveChangesAsync(ct);

        return ToDto(cliente);
    }

    public async Task<ClienteDto> ActualizarAsync(int id, ActualizarClienteRequest request, CancellationToken ct = default)
    {
        await _actualizarValidator.ValidateAndThrowAsync(request, ct);

        var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.Id == id && c.Activo, ct)
            ?? throw new NotFoundException(nameof(Cliente), id);

        cliente.Actualizar(request.Nombre, request.Email, request.Telefono);
        await _db.SaveChangesAsync(ct);

        return ToDto(cliente);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.Id == id && c.Activo, ct)
            ?? throw new NotFoundException(nameof(Cliente), id);

        cliente.Desactivar();
        await _db.SaveChangesAsync(ct);
    }
}
