using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Application.Common.Models;
using GestionOperativa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionOperativa.Application.Features.Clientes;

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

    public async Task<PagedResult<ClienteDto>> ListarAsync(string? buscar, int pagina, int tamano, CancellationToken ct = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 100);

        var query = _db.Clientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            query = query.Where(c => c.Nombre.Contains(texto) || c.Identificacion.Contains(texto));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Nombre)
            .Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);

        return new PagedResult<ClienteDto>(items.Select(ToDto).ToList(), total, pagina, tamano);
    }

    public async Task<ClienteDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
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

        var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Cliente), id);

        cliente.Actualizar(request.Nombre, request.Email, request.Telefono);
        await _db.SaveChangesAsync(ct);

        return ToDto(cliente);
    }
}