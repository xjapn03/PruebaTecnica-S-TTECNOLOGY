using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PruebaTecnica.Api.Errors;
using PruebaTecnica.Application.Exceptions;
using PruebaTecnica.Domain.Exceptions;

namespace PruebaTecnica.IntegrationTests.Contract;

public sealed class GlobalExceptionHandlerTests
{
    private static readonly string[] NombreObligatorio = ["El nombre es obligatorio"];

    [Fact]
    public async Task TryHandleAsync_maps_not_found_to_404()
    {
        // Arrange
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var context = new DefaultHttpContext();
        var exception = new NotFoundException("No existe el producto");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.Equal(404, service.Context!.ProblemDetails.Status);
        Assert.Equal("No existe el producto", service.Context.ProblemDetails.Extensions["mensaje"]);
        Assert.Empty((IEnumerable<string>)service.Context.ProblemDetails.Extensions["errores"]!);
    }

    [Fact]
    public async Task TryHandleAsync_maps_validation_errors_to_400()
    {
        // Arrange
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var context = new DefaultHttpContext();
        var exception = new RequestValidationException(NombreObligatorio);

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        var errores = (IEnumerable<string>)service.Context!.ProblemDetails.Extensions["errores"]!;
        Assert.Contains("El nombre es obligatorio", errores);
    }

    [Fact]
    public async Task TryHandleAsync_maps_domain_errors_to_400()
    {
        // Arrange
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var context = new DefaultHttpContext();
        var exception = new DomainException("El precio debe ser mayor que 0");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("El precio debe ser mayor que 0", service.Context!.ProblemDetails.Extensions["mensaje"]);
    }

    [Fact]
    public async Task TryHandleAsync_maps_unauthorized_to_401()
    {
        // Arrange
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var context = new DefaultHttpContext();
        var exception = new UnauthorizedException("Credenciales inválidas");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Equal("Credenciales inválidas", service.Context!.ProblemDetails.Extensions["mensaje"]);
        Assert.Empty((IEnumerable<string>)service.Context.ProblemDetails.Extensions["errores"]!);
    }

    [Fact]
    public async Task TryHandleAsync_hides_internal_error_details()
    {
        // Arrange
        var service = new CapturingProblemDetailsService();
        var handler = CreateHandler(service);
        var context = new DefaultHttpContext();
        var exception = new InvalidOperationException("database password leaked");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        var detail = service.Context!.ProblemDetails.Detail;
        Assert.Equal("Ocurrió un error interno.", detail);
        Assert.DoesNotContain("password", detail);
    }

    private static GlobalExceptionHandler CreateHandler(CapturingProblemDetailsService service)
    {
        return new GlobalExceptionHandler(service, NullLogger<GlobalExceptionHandler>.Instance);
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetailsContext? Context { get; private set; }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Context = context;
            return ValueTask.FromResult(true);
        }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Context = context;
            return ValueTask.CompletedTask;
        }
    }
}
