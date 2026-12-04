using System.Globalization;
using Northgate.Domain.Rating;

namespace Northgate.Domain.Reviews;

public sealed class ReviewRuleSettings
{
    public const string Section = "QuoteReview";

    // Defaults live in appsettings.json: the configuration binder appends to pre-filled lists instead of replacing them.
    public bool Enabled { get; set; }
    public string Version { get; set; } = "";
    public decimal LargeSumInsuredThreshold { get; set; }
    public List<BusinessType> HazardousTrades { get; set; } = [];
    public decimal HazardousTradeThreshold { get; set; }
}

public sealed class ReviewReason
{
    private ReviewReason() { }

    public ReviewReason(string code, string message)
    {
        Code = code;
        Message = message;
    }

    public string Code { get; private set; } = default!;
    public string Message { get; private set; } = default!;
}

public sealed record ReviewEvaluation(bool Required, string? RuleVersion, IReadOnlyList<ReviewReason> Reasons)
{
    public static readonly ReviewEvaluation NotRequired = new(false, null, []);
}

public sealed record ReviewCondition(string Code, string Description);

public static class ReviewRule
{
    public const string LargeSumInsured = "LARGE_SUM_INSURED";
    public const string HazardousTrade = "HAZARDOUS_TRADE";

    private static readonly CultureInfo Display = CultureInfo.GetCultureInfo("en-IE");

    public static ReviewEvaluation Evaluate(BusinessType type, decimal insuredValue, ReviewRuleSettings settings)
    {
        if (!settings.Enabled) return new ReviewEvaluation(false, settings.Version, []);

        var reasons = new List<ReviewReason>();
        if (insuredValue > settings.LargeSumInsuredThreshold)
            reasons.Add(new(LargeSumInsured,
                $"Insured value above {Amount(settings.LargeSumInsuredThreshold)}: large sums insured need a second check of rate and risk."));
        if (settings.HazardousTrades.Contains(type) && insuredValue > settings.HazardousTradeThreshold)
            reasons.Add(new(HazardousTrade,
                $"{BusinessTypes.Get(type).Label} with insured value above {Amount(settings.HazardousTradeThreshold)}: high-hazard trades need a second check."));

        return new ReviewEvaluation(reasons.Count > 0, settings.Version, reasons);
    }

    public static IReadOnlyList<ReviewCondition> Describe(ReviewRuleSettings settings) =>
    [
        new(LargeSumInsured, $"Insured value above {Amount(settings.LargeSumInsuredThreshold)}."),
        new(HazardousTrade,
            $"{string.Join(" or ", settings.HazardousTrades.Select(t => BusinessTypes.Get(t).Label))} with insured value above {Amount(settings.HazardousTradeThreshold)}."),
    ];

    private static string Amount(decimal value) => value.ToString("N2", Display);
}
