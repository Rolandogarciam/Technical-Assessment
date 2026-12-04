using Northgate.Domain.Errors;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;
using Northgate.Domain.Reviews;

namespace Northgate.Domain.Tests;

public class ReviewTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly DateTime Now = new(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);

    public static ReviewRuleSettings Defaults() => new()
    {
        Enabled = true,
        Version = "2026-12",
        LargeSumInsuredThreshold = 1_000_000m,
        HazardousTrades = [BusinessType.Restaurant, BusinessType.Workshop],
        HazardousTradeThreshold = 750_000m,
    };

    private static string[] Codes(BusinessType type, decimal value, ReviewRuleSettings? settings = null) =>
        ReviewRule.Evaluate(type, value, settings ?? Defaults()).Reasons.Select(r => r.Code).ToArray();

    private static Quote Pending(string createdBy = "maria.lopez")
    {
        var input = QuoteInput.Validate("Taller Ruiz", "Workshop", 800_000m, new DateOnly(2026, 12, 10), Today);
        return Quote.Create("q", "Q-2026-000009", input, Today, Now, createdBy, ReviewRule.Evaluate(input.BusinessType, input.InsuredValue, Defaults()));
    }

    [Fact]
    public void Large_sum_insured_triggers_review() => Assert.Equal(["LARGE_SUM_INSURED"], Codes(BusinessType.Office, 1_200_000m));

    [Fact]
    public void Hazardous_trade_triggers_review() => Assert.Equal(["HAZARDOUS_TRADE"], Codes(BusinessType.Workshop, 800_000m));

    [Fact]
    public void Both_reasons_can_apply() => Assert.Equal(["LARGE_SUM_INSURED", "HAZARDOUS_TRADE"], Codes(BusinessType.Restaurant, 1_500_000m));

    [Theory]
    [InlineData(BusinessType.Office, "1000000")]
    [InlineData(BusinessType.Restaurant, "750000")]
    [InlineData(BusinessType.Restaurant, "600000")]
    [InlineData(BusinessType.RetailShop, "900000")]
    public void Boundaries_and_other_quotes_need_no_review(BusinessType type, string value) => Assert.Empty(Codes(type, decimal.Parse(value)));

    [Fact]
    public void Reasons_explain_themselves()
    {
        var reason = ReviewRule.Evaluate(BusinessType.Workshop, 800_000m, Defaults()).Reasons.Single();
        Assert.Contains("Workshop with insured value above 750,000.00", reason.Message);
    }

    [Fact]
    public void Disabled_rule_never_requires_review()
    {
        var settings = Defaults();
        settings.Enabled = false;
        Assert.False(ReviewRule.Evaluate(BusinessType.Restaurant, 2_000_000m, settings).Required);
    }

    [Fact]
    public void Thresholds_come_from_settings()
    {
        var settings = Defaults();
        settings.LargeSumInsuredThreshold = 500_000m;
        settings.Version = "2027-01";
        var evaluation = ReviewRule.Evaluate(BusinessType.Office, 600_000m, settings);
        Assert.Equal((true, "2027-01"), (evaluation.Required, evaluation.RuleVersion));
    }

    [Fact]
    public void Pending_quote_is_approved_by_another_agent()
    {
        var quote = Pending();
        Assert.Equal(QuoteStatus.PendingReview, quote.StatusOn(Today));

        quote.Review("Approve", " Sprinklers verified ", "ana.garcia", Today, Now);

        Assert.Equal(QuoteStatus.Approved, quote.StatusOn(Today));
        Assert.Equal((ReviewDecision.Approved, "ana.garcia", Now, "Sprinklers verified"), (quote.ReviewDecision, quote.ReviewedBy, quote.ReviewedAt, quote.ReviewNotes));
    }

    [Fact]
    public void Rejected_stays_rejected_after_expiry()
    {
        var quote = Pending();
        quote.Review("reject", "Poor fire protection", "ana.garcia", Today, Now);
        Assert.Equal(QuoteStatus.Rejected, quote.StatusOn(new DateOnly(2027, 6, 1)));
    }

    [Fact]
    public void Pending_quote_expires() => Assert.Equal(QuoteStatus.Expired, Pending().StatusOn(new DateOnly(2027, 1, 4)));

    [Fact]
    public void Creator_cannot_review_own_quote()
    {
        var quote = Pending();
        var ex = Assert.Throws<DomainException>(() => quote.Review("Approve", "Looks fine", "MARIA.LOPEZ", Today, Now));
        Assert.Equal(("REVIEW_BY_CREATOR", 422), (ex.Code, ex.Status));
        Assert.Equal(QuoteStatus.PendingReview, quote.StatusOn(Today));
    }

    [Fact]
    public void Preconditions_are_enforced()
    {
        var input = QuoteInput.Validate("Acme", "Office", 200_000m, new DateOnly(2026, 12, 10), Today);
        var notRequired = Quote.Create("q", "Q", input, Today, Now, "maria.lopez");
        Assert.Equal("QUOTE_REVIEW_NOT_REQUIRED", Assert.Throws<DomainException>(() => notRequired.Review("Approve", "ok ok", "ana.garcia", Today, Now)).Code);

        var reviewed = Pending();
        reviewed.Review("Approve", "Fine", "ana.garcia", Today, Now);
        Assert.Equal("QUOTE_ALREADY_REVIEWED", Assert.Throws<DomainException>(() => reviewed.Review("Reject", "Changed mind", "juan.perez", Today, Now)).Code);

        var expired = Assert.Throws<DomainException>(() => Pending().Review("Approve", "Late", "ana.garcia", new DateOnly(2027, 1, 4), Now));
        Assert.Equal(("QUOTE_EXPIRED", 422), (expired.Code, expired.Status));
    }

    [Theory]
    [InlineData(null, "Fine", "decision", "DECISION_REQUIRED")]
    [InlineData("Maybe", "Fine", "decision", "DECISION_UNKNOWN")]
    [InlineData("Approve", "ok", "notes", "NOTES_LENGTH")]
    public void Invalid_review_input(string? decision, string notes, string field, string code)
    {
        var error = Assert.Single(Assert.Throws<ValidationException>(() => Pending().Review(decision, notes, "ana.garcia", Today, Now)).Errors);
        Assert.Equal((field, code), (error.Field, error.Code));
    }
}
