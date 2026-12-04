namespace Northgate.Domain.Rating;

public enum BusinessType
{
    Office,
    RetailShop,
    Restaurant,
    Workshop,
}

public sealed record BusinessTypeInfo(BusinessType Code, string Label, decimal RatePerThousand);

public static class BusinessTypes
{
    public static readonly IReadOnlyList<BusinessTypeInfo> All =
    [
        new(BusinessType.Office, "Office", 1.20m),
        new(BusinessType.RetailShop, "Retail shop", 2.10m),
        new(BusinessType.Restaurant, "Restaurant", 3.40m),
        new(BusinessType.Workshop, "Workshop", 4.50m),
    ];

    public static BusinessTypeInfo Get(BusinessType code) => All.Single(t => t.Code == code);

    // Enum.TryParse alone would accept numeric strings such as "2".
    public static bool TryParse(string? value, out BusinessType code)
    {
        var match = All.FirstOrDefault(t => string.Equals(t.Code.ToString(), value, StringComparison.OrdinalIgnoreCase));
        code = match?.Code ?? default;
        return match is not null;
    }
}
