using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PruebaTecnica.Application.Exceptions;
using PruebaTecnica.Domain.Exceptions;

namespace PruebaTecnica.Api.Errors;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string InternalErrorMessage = "Ocurrió un error interno.";

    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, message) = exception switch
        {
            RequestValidationException validation => (
                StatusCodes.Status400BadRequest,
                "Solicitud inválida",
                validation.Message),
            NotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Recurso no encontrado",
                notFound.Message),
            DomainException domain => (
                StatusCodes.Status400BadRequest,
                "Solicitud inválida",
                domain.Message),
            UnauthorizedException unauthorized => (
                StatusCodes.Status401Unauthorized,
                "No autorizado",
                unauthorized.Message),
            BadHttpRequestException or JsonException => (
                StatusCodes.Status400BadRequest,
                "Solicitud inválida",
                "La solicitud no es válida."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Error interno",
                InternalErrorMessage)
        };

        IReadOnlyCollection<string> errors = exception is RequestValidationException validationException
            ? validationException.Errors
            : Array.Empty<string>();

        if (status == StatusCodes.Status500InternalServerError)
        {
            var sanitizedPath = SanitizeForLog(httpContext.Request.Path.Value);
            _logger.LogError(exception, "Unhandled exception while processing {Path}", sanitizedPath);
        }

        httpContext.Response.StatusCode = status;

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = message,
            Instance = httpContext.Request.Path.Value
        };
        problemDetails.Extensions["mensaje"] = message;
        problemDetails.Extensions["errores"] = errors;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }

    private static string SanitizeForLog(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Replace("\r", string.Empty)
            .Replace("\n", string.Empty);
    }
}
