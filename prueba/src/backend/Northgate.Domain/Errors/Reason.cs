namespace Northgate.Domain.Errors;

public static class Reason
{
    public const int MinLength = 3;
    public const int MaxLength = 300;

    // Returns the trimmed reason, the fallback when none is given and one is allowed, or throws.
    public static string Validate(string? reason, string? fallback)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            if (fallback is not null) return fallback;
            throw new ValidationException([new FieldError("reason", "REASON_REQUIRED", "A reason is required.")]);
        }

        if (trimmed.Length is < MinLength or > MaxLength)
            throw new ValidationException([new FieldError("reason", "REASON_LENGTH", $"Reason must be between {MinLength} and {MaxLength} characters.")]);

        return trimmed;
    }
}
