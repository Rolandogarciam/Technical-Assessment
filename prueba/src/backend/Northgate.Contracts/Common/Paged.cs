namespace Northgate.Contracts.Common;

public sealed record Paged<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount, int TotalPages);
