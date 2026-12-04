using Northgate.Domain.Rating;

namespace Northgate.Domain.Tests;

public class RatingEngineTests
{
    [Theory]
    [InlineData(BusinessType.Office, "1.20")]
    [InlineData(BusinessType.RetailShop, "2.10")]
    [InlineData(BusinessType.Restaurant, "3.40")]
    [InlineData(BusinessType.Workshop, "4.50")]
    // Rates come in as text: a double literal cast to decimal is not exact (.NET 11 keeps the full binary value).
    public void Each_business_type_has_its_rate(BusinessType type, string rate) =>
        Assert.Equal(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), BusinessTypes.Get(type).RatePerThousand);

    [Fact]
    public void Exactly_four_business_types_exist() => Assert.Equal(4, BusinessTypes.All.Count);

    [Theory]
    [InlineData("Hotel")]
    [InlineData("2")]
    [InlineData("")]
    public void Unknown_business_type_is_rejected(string value) => Assert.False(BusinessTypes.TryParse(value, out _));

    [Theory]
    // type, insured value, expected annual, loading applied, minimum applied
    [InlineData(BusinessType.Office, "200000", "240.00", false, false)]
    [InlineData(BusinessType.RetailShop, "500000", "1050.00", false, false)]
    [InlineData(BusinessType.Restaurant, "600000", "2244.00", true, false)]
    [InlineData(BusinessType.Office, "500000.01", "660.00", true, false)]
    [InlineData(BusinessType.Office, "10000", "150.00", false, true)]
    [InlineData(BusinessType.Workshop, "2000000", "9900.00", true, false)]
    [InlineData(BusinessType.RetailShop, "12345.67", "150.00", false, true)]
    [InlineData(BusinessType.Office, "123456.25", "150.00", false, true)]
    public void Annual_premium_follows_rating_rules(BusinessType type, string insured, string expected, bool loading, bool minimum)
    {
        var result = RatingEngine.Rate(type, decimal.Parse(insured));

        Assert.Equal(decimal.Parse(expected), result.AnnualPremium);
        Assert.Equal(loading, result.LargeValueLoadingApplied);
        Assert.Equal(minimum, result.MinimumApplied);
    }

    [Fact]
    public void Restaurant_above_threshold_breakdown()
    {
        var result = RatingEngine.Rate(BusinessType.Restaurant, 600_000m);

        Assert.Equal(2040.00m, result.BasePremium);
        Assert.Equal(204.00m, result.LargeValueLoading);
        Assert.Equal(2244.00m, result.CalculatedPremium);
    }

    [Fact]
    public void Minimum_is_applied_after_calculation()
    {
        var result = RatingEngine.Rate(BusinessType.Office, 10_000m);

        Assert.Equal(12.00m, result.CalculatedPremium);
        Assert.Equal(150.00m, result.AnnualPremium);
    }

    [Fact]
    public void Fractional_premium_is_rounded_to_two_decimals()
    {
        Assert.Equal(25.93m, RatingEngine.Rate(BusinessType.RetailShop, 12_345.67m).CalculatedPremium);
    }

    [Fact]
    public void Midpoint_rounds_away_from_zero()
    {
        Assert.Equal(148.15m, RatingEngine.Rate(BusinessType.Office, 123_456.25m).BasePremium);
    }

    [Theory]
    [InlineData("2026-12-15", "2027-12-14")]
    [InlineData("2026-12-10", "2027-12-09")]
    [InlineData("2028-02-29", "2029-02-28")]
    [InlineData("2027-03-01", "2028-02-29")]
    [InlineData("2027-01-01", "2027-12-31")]
    public void Term_ends_the_day_before_same_date_next_year(string start, string end) =>
        Assert.Equal(DateOnly.Parse(end), PolicyTerm.EndDate(DateOnly.Parse(start)));
}
