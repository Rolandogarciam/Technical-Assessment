namespace Northgate.Domain.Errors;

public sealed record FieldError(string Field, string Code, string Message);

public sealed class ValidationException(IReadOnlyList<FieldError> errors) : Exception("The request has invalid fields.")
{
    public IReadOnlyList<FieldError> Errors { get; } = errors;
}

public class DomainException(string code, int status, string title, string detail) : Exception(detail)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
    public string Title { get; } = title;
    public string Detail { get; } = detail;
}

public sealed class NotFoundException(string code, string detail) : DomainException(code, 404, "Resource not found.", detail);
