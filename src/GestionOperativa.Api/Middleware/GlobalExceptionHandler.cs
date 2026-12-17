using FluentValidation;
using GestionOperativa.Application.Common.Exceptions;
using GestionOperativa.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GestionOperativa.Api.Middleware;

/// <summary>Convierte las excepciones de la aplicación en respuestas HTTP con formato ProblemDetails.</summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // El cliente canceló la petición: no es un error del servidor
        if (exception is OperationCanceledException)
        {
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var problem = new ProblemDetails { Instance = httpContext.Request.Path };

        switch (exception)
        {
            case ValidationException ve:
                problem.Status = StatusCodes.Status400BadRequest;
                problem.Title = "Error de validación";
                problem.Extensions["errors"] = ve.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
                break;

            case UnauthorizedAccessException:
                problem.Status = StatusCodes.Status401Unauthorized;
                problem.Title = "No autorizado";
                problem.Detail = exception.Message;
                break;

            case NotFoundException:
                problem.Status = StatusCodes.Status404NotFound;
                problem.Title = "Recurso no encontrado";
                problem.Detail = exception.Message;
                break;

            case ConflictException:
            case DomainException:             // reglas del dominio (ej. stock insuficiente)
                problem.Status = StatusCodes.Status409Conflict;
                problem.Title = "Conflicto";
                problem.Detail = exception.Message;
                break;

            case ArgumentException:           // datos inválidos detectados por el dominio
                problem.Status = StatusCodes.Status400BadRequest;
                problem.Title = "Solicitud inválida";
                problem.Detail = exception.Message;
                break;

            default:
                // El detalle real solo va al log: puede revelar datos internos
                _logger.LogError(exception, "Error no controlado en {Path}", httpContext.Request.Path);
                problem.Status = StatusCodes.Status500InternalServerError;
                problem.Title = "Error interno del servidor";
                problem.Detail = "Ocurrió un error inesperado. Intenta nuevamente.";
                break;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
