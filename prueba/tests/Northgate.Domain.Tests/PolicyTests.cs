using Northgate.Domain.Errors;
using Northgate.Domain.Policies;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;

namespace Northgate.Domain.Tests;

public class PolicyTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly DateTime Now = new(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);

    public static Quote NewQuote(string type = "Restaurant", decimal value = 600_000m, string start = "2026-12-10") =>
        Quote.Create("q1", "Q-2026-000001", QuoteInput.Validate("Café Lumière", type, value, DateOnly.Parse(start), Today), Today, Now, "maria.lopez");

    public static Policy NewPolicy(Quote? quote = null) =>
        Policy.Issue("p1", "P-2026-000001", quote ?? NewQuote(), "maria.lopez", "Policy issued from quote Q-2026-000001", Now);

    [Fact]
    public void Issue_takes_quote_data_and_premium()
    {
        var policy = NewPolicy();

        Assert.Equal(2244.00m, policy.AnnualPremiumInForce);
        Assert.Equal(600_000m, policy.InsuredValue);
        Assert.Equal(new DateOnly(2026, 12, 10), policy.StartDate);
        Assert.Equal(new DateOnly(2027, 12, 9), policy.EndDate);
        Assert.Equal(365, policy.TotalTermDays);
        Assert.Equal(BusinessType.Restaurant, policy.BusinessType);
        Assert.Equal("maria.lopez", policy.IssuedBy);
    }

    [Fact]
    public void Issue_records_version_one_and_movement_one()
    {
        var policy = NewPolicy();

        var version = Assert.Single(policy.Versions);
        Assert.Equal((1, PolicyEventType.Issue, 2244.00m), (version.VersionNumber, version.Type, version.AnnualPremium));

        var movement = Assert.Single(policy.Movements);
        Assert.Equal(1, movement.Sequence);
        Assert.Equal(PolicyEventType.Issue, movement.Type);
        Assert.Equal(new DateOnly(2026, 12, 10), movement.EffectiveDate);
        Assert.Equal((365, 365), (movement.DaysRemaining, movement.TotalTermDays));
        Assert.Equal((0m, 2244.00m, 2244.00m), (movement.AnnualPremiumBefore, movement.AnnualPremiumAfter, movement.Amount));
        Assert.Equal(("maria.lopez", Now), (movement.PerformedBy, movement.PerformedAt));
        Assert.Equal(2244.00m, policy.NetPremium);
    }

    [Fact]
    public void Leap_year_term_has_366_days()
    {
        var quote = Quote.Create("q", "Q", QuoteInput.Validate("Acme", "Office", 200_000m, new DateOnly(2027, 3, 1), new DateOnly(2027, 2, 1)),
            new DateOnly(2027, 2, 1), Now, "a.b");
        Assert.Equal(366, NewPolicy(quote).TotalTermDays);
    }

    [Theory]
    [InlineData("2026-12-04", PolicyStatus.Active)]
    [InlineData("2027-12-09", PolicyStatus.Active)]
    [InlineData("2027-12-10", PolicyStatus.Expired)]
    public void Status_depends_on_end_date(string today, PolicyStatus expected) =>
        Assert.Equal(expected, NewPolicy().StatusOn(DateOnly.Parse(today)));

    [Fact]
    public void Issued_quote_status_overrides_expiry()
    {
        var quote = NewQuote();
        quote.MarkIssued("p1", "P-2026-000001");

        Assert.Equal(QuoteStatus.Issued, quote.StatusOn(new DateOnly(2027, 6, 1)));
    }

    [Fact]
    public void Reason_defaults_when_missing_and_is_validated_when_given()
    {
        Assert.Equal("fallback", Reason.Validate("  ", "fallback"));
        Assert.Equal("Client signed", Reason.Validate(" Client signed ", "fallback"));
        Assert.Equal("REASON_LENGTH", Assert.Throws<ValidationException>(() => Reason.Validate("ok", "fallback")).Errors[0].Code);
        Assert.Equal("REASON_LENGTH", Assert.Throws<ValidationException>(() => Reason.Validate(new string('a', 301), null)).Errors[0].Code);
        Assert.Equal("REASON_REQUIRED", Assert.Throws<ValidationException>(() => Reason.Validate(null, null)).Errors[0].Code);
    }
}
