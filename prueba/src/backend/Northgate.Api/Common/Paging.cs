using Northgate.Contracts.Common;
using Northgate.Domain.Errors;

namespace Northgate.Api.Common;


public sealed record PageRequest(int Page, int PageSize)
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    public int Skip => (Page - 1) * PageSize;

    public static PageRequest From(int? page, int? pageSize, List<FieldError> errors)
    {
        var p = page ?? 1;
        var size = pageSize ?? DefaultPageSize;
        if (p < 1)
            errors.Add(new("page", "PAGE_OUT_OF_RANGE", "Page must be 1 or greater."));
        if (size is < 1 or > MaxPageSize)
            errors.Add(new("pageSize", "PAGE_OUT_OF_RANGE", $"Page size must be between 1 and {MaxPageSize}."));
        return new PageRequest(p, size);
    }

    public Paged<T> ToPaged<T>(IReadOnlyList<T> items, long total) =>
        new(items, Page, PageSize, total, (int)Math.Max(1, (total + PageSize - 1) / PageSize));
}

public static class EnumFilter
{
    public static TEnum? Parse<TEnum>(string? value, string field, List<FieldError> errors) where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!int.TryParse(value, out _) && Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed)) return parsed;
        errors.Add(new(field, "STATUS_UNKNOWN", $"{field} must be one of: {string.Join(", ", Enum.GetNames<TEnum>())}."));
        return null;
    }
}
