namespace Northgate.Domain.Rating;

public sealed class RatingResult
{
    public decimal RatePerThousand { get; init; }
    public decimal BasePremium { get; init; }
    public bool LargeValueLoadingApplied { get; init; }
    public decimal LargeValueLoading { get; init; }
    public decimal CalculatedPremium { get; init; }
    public bool MinimumApplied { get; init; }
    public decimal AnnualPremium { get; init; }
}

public static class RatingEngine
{
    public const decimal MinInsuredValue = 10_000m;
    public const decimal MaxInsuredValue = 2_000_000m;
    public const decimal LargeValueThreshold = 500_000m;
    public const decimal LargeValueLoadingRate = 0.10m;
    public const decimal MinimumAnnualPremium = 150.00m;

    public static RatingResult Rate(BusinessType businessType, decimal insuredValue)
    {
        var rate = BusinessTypes.Get(businessType).RatePerThousand;
        var basePremium = insuredValue / 1000m * rate;
        var loadingApplied = insuredValue > LargeValueThreshold;
        var loading = loadingApplied ? basePremium * LargeValueLoadingRate : 0m;
        // Round once on the total so the authoritative premium carries no intermediate rounding error.
        var calculated = Money.Round(basePremium + loading);
        var minimumApplied = calculated < MinimumAnnualPremium;

        return new RatingResult
        {
            RatePerThousand = rate,
            BasePremium = Money.Round(basePremium),
            LargeValueLoadingApplied = loadingApplied,
            LargeValueLoading = Money.Round(loading),
            CalculatedPremium = calculated,
            MinimumApplied = minimumApplied,
            AnnualPremium = minimumApplied ? MinimumAnnualPremium : calculated,
        };
    }
}
