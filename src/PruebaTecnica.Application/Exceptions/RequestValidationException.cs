namespace PruebaTecnica.Application.Exceptions;

public sealed class RequestValidationException : Exception
{
    public RequestValidationException(IReadOnlyCollection<string> errors)
        : base("Existen errores de validación")
    {
        Errors = errors;
    }

    public IReadOnlyCollection<string> Errors { get; }
}
