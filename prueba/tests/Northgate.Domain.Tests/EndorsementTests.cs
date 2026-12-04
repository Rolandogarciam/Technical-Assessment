using Northgate.Domain.Errors;
using Northgate.Domain.Policies;
using static Northgate.Domain.Tests.PolicyTests;

namespace Northgate.Domain.Tests;

public class EndorsementTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly DateTime Now = new(2026, 12, 4, 11, 0, 0, DateTimeKind.Utc);

    private static Policy Endorsed(decimal value, string effective, Policy? policy = null)
    {
        policy ??= NewPolicy();
        policy.Endorse(value, DateOnly.Parse(effective), "Client request", Today, "juan.perez", Now);
        return policy;
    }

    private static FieldError SingleError(Action act) => Assert.Single(Assert.Throws<ValidationException>(act).Errors);

    [Fact]
    public void Increase_mid_term_charges_additional_premium_for_days_left()
    {
        var policy = Endorsed(800_000m, "2027-06-10");

        Assert.Equal(2992.00m, policy.AnnualPremiumInForce);
        Assert.Equal(800_000m, policy.InsuredValue);
        var version = policy.Versions[^1];
        Assert.Equal((2, PolicyEventType.Endorsement, new DateOnly(2027, 6, 10)), (version.VersionNumber, version.Type, version.EffectiveDate));

        var m = policy.Movements[^1];
        Assert.Equal((2, PolicyEventType.Endorsement), (m.Sequence, m.Type));
        Assert.Equal((183, 365), (m.DaysRemaining, m.TotalTermDays));
        Assert.Equal((2244.00m, 2992.00m, 375.02m), (m.AnnualPremiumBefore, m.AnnualPremiumAfter, m.Amount));
        Assert.Equal(("juan.perez", Now, "Client request"), (m.PerformedBy, m.PerformedAt, m.Reason));
        Assert.Equal(2619.02m, policy.NetPremium);
    }

    [Fact]
    public void Decrease_mid_term_returns_premium() =>
        Assert.Equal(-443.21m, Endorsed(400_000m, "2027-06-10").Movements[^1].Amount);

    [Fact]
    public void Endorsement_on_start_date_covers_full_term()
    {
        var m = Endorsed(800_000m, "2026-12-10").Movements[^1];
        Assert.Equal((365, 748.00m), (m.DaysRemaining, m.Amount));
    }

    [Fact]
    public void Endorsement_on_last_day_covers_one_day()
    {
        var m = Endorsed(800_000m, "2027-12-09").Movements[^1];
        Assert.Equal((1, 2.05m), (m.DaysRemaining, m.Amount));
    }

    [Fact]
    public void Endorsement_without_premium_change_records_zero_movement()
    {
        var policy = NewPolicy(NewQuote(type: "Office", value: 10_000m));
        Endorsed(20_000m, "2027-01-01", policy);

        Assert.Equal(0.00m, policy.Movements[^1].Amount);
        Assert.Equal(2, policy.Versions.Count);
        Assert.Equal(20_000m, policy.InsuredValue);
    }

    [Fact]
    public void Earlier_movements_are_never_changed()
    {
        var policy = NewPolicy();
        var first = policy.Movements[0];
        var snapshot = (first.Sequence, first.Amount, first.EffectiveDate, first.PerformedBy, first.PerformedAt, first.Reason);

        Endorsed(800_000m, "2027-01-01", policy);
        Endorsed(300_000m, "2027-06-10", policy);

        Assert.Same(first, policy.Movements[0]);
        Assert.Equal(snapshot, (first.Sequence, first.Amount, first.EffectiveDate, first.PerformedBy, first.PerformedAt, first.Reason));
        Assert.Equal([1, 2, 3], policy.Movements.Select(m => m.Sequence));
        Assert.Equal(policy.Movements.Sum(m => m.Amount), policy.NetPremium);
    }

    [Fact]
    public void Each_change_bumps_the_revision()
    {
        var policy = NewPolicy();
        var before = policy.Revision;
        Endorsed(800_000m, "2027-01-01", policy);
        Assert.Equal(before + 1, policy.Revision);
    }

    [Theory]
    [InlineData("2026-12-03", "EFFECTIVE_DATE_IN_PAST")]
    [InlineData("2026-12-05", "EFFECTIVE_DATE_OUTSIDE_TERM")]
    [InlineData("2027-12-10", "EFFECTIVE_DATE_OUTSIDE_TERM")]
    public void Invalid_effective_date(string effective, string code)
    {
        var error = SingleError(() => Endorsed(800_000m, effective));
        Assert.Equal(("effectiveDate", code), (error.Field, error.Code));
    }

    [Fact]
    public void Effective_date_before_latest_change_is_rejected()
    {
        var policy = Endorsed(800_000m, "2027-06-10");
        Assert.Equal("EFFECTIVE_DATE_BEFORE_LAST_CHANGE", SingleError(() => Endorsed(700_000m, "2027-03-01", policy)).Code);
    }

    [Theory]
    [InlineData("2500000", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("50000.123", "INSURED_VALUE_PRECISION")]
    public void Invalid_new_insured_value(string value, string code)
    {
        var error = SingleError(() => Endorsed(decimal.Parse(value), "2027-01-01"));
        Assert.Equal(("newInsuredValue", code), (error.Field, error.Code));
    }

    [Fact]
    public void Reason_is_required_and_all_field_errors_are_reported_together()
    {
        var errors = Assert.Throws<ValidationException>(() =>
            NewPolicy().Endorse(null, null, " ", Today, "a.b", Now)).Errors;
        Assert.Equal(["newInsuredValue", "effectiveDate", "reason"], errors.Select(e => e.Field));
        Assert.Equal("REASON_REQUIRED", errors[2].Code);
    }

    [Fact]
    public void Same_value_is_422()
    {
        var ex = Assert.Throws<DomainException>(() => Endorsed(600_000m, "2027-01-01"));
        Assert.Equal(("ENDORSEMENT_NO_CHANGE", 422), (ex.Code, ex.Status));
    }

    [Fact]
    public void Expired_policy_cannot_be_endorsed()
    {
        var ex = Assert.Throws<DomainException>(() =>
            NewPolicy().Endorse(800_000m, new DateOnly(2027, 12, 10), "Late", new DateOnly(2027, 12, 10), "a.b", Now));
        Assert.Equal(("POLICY_EXPIRED", 409), (ex.Code, ex.Status));
    }
}
