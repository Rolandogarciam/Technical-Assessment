using Northgate.Domain.Errors;
using Northgate.Domain.Policies;
using static Northgate.Domain.Tests.PolicyTests;

namespace Northgate.Domain.Tests;

public class CancellationTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly DateTime Now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    private static Policy Cancelled(string effective, Policy? policy = null)
    {
        policy ??= NewPolicy();
        policy.Cancel(DateOnly.Parse(effective), "Business closed", Today, "juan.perez", Now);
        return policy;
    }

    [Fact]
    public void Cancel_mid_term_refunds_days_left()
    {
        var policy = Cancelled("2027-06-10");

        Assert.Equal(PolicyStatus.Cancelled, policy.StatusOn(Today));
        Assert.Equal(0m, policy.AnnualPremiumInForce);
        Assert.Equal(new DateOnly(2027, 6, 10), policy.CancellationEffectiveDate);
        Assert.Equal(Now, policy.CancelledAt);

        var version = policy.Versions[^1];
        Assert.Equal((PolicyEventType.Cancellation, 0m, 600_000m), (version.Type, version.AnnualPremium, version.InsuredValue));
        var m = policy.Movements[^1];
        Assert.Equal((2, PolicyEventType.Cancellation, 183, 365), (m.Sequence, m.Type, m.DaysRemaining, m.TotalTermDays));
        Assert.Equal((2244.00m, 0m, -1125.07m), (m.AnnualPremiumBefore, m.AnnualPremiumAfter, m.Amount));
        Assert.Equal(("juan.perez", Now, "Business closed"), (m.PerformedBy, m.PerformedAt, m.Reason));
    }

    [Fact]
    public void Cancel_on_start_date_refunds_everything()
    {
        var policy = Cancelled("2026-12-10");
        Assert.Equal(-2244.00m, policy.Movements[^1].Amount);
        Assert.Equal(0m, policy.NetPremium);
    }

    [Fact]
    public void Cancel_on_last_day_refunds_one_day() => Assert.Equal(-6.15m, Cancelled("2027-12-09").Movements[^1].Amount);

    [Fact]
    public void Cancel_after_endorsement_refunds_premium_in_force()
    {
        var policy = NewPolicy();
        policy.Endorse(800_000m, new DateOnly(2027, 6, 10), "More stock", Today, "a.b", Now);
        var before = policy.Movements.Select(m => (m.Sequence, m.Amount)).ToList();

        Cancelled("2027-09-01", policy);

        Assert.Equal((100, -819.73m), (policy.Movements[^1].DaysRemaining, policy.Movements[^1].Amount));
        Assert.Equal(before, policy.Movements.Take(2).Select(m => (m.Sequence, m.Amount)));
    }

    [Theory]
    [InlineData("2026-12-03", "EFFECTIVE_DATE_IN_PAST")]
    [InlineData("2027-12-10", "EFFECTIVE_DATE_OUTSIDE_TERM")]
    public void Invalid_effective_date(string effective, string code) =>
        Assert.Equal(code, Assert.Single(Assert.Throws<ValidationException>(() => Cancelled(effective)).Errors).Code);

    [Fact]
    public void Effective_date_before_latest_change_is_rejected()
    {
        var policy = NewPolicy();
        policy.Endorse(800_000m, new DateOnly(2027, 6, 10), "More stock", Today, "a.b", Now);
        Assert.Equal("EFFECTIVE_DATE_BEFORE_LAST_CHANGE", Assert.Single(Assert.Throws<ValidationException>(() => Cancelled("2027-03-01", policy)).Errors).Code);
    }

    [Fact]
    public void Reason_is_required()
    {
        var error = Assert.Single(Assert.Throws<ValidationException>(() => NewPolicy().Cancel(new DateOnly(2027, 1, 1), null, Today, "a.b", Now)).Errors);
        Assert.Equal(("reason", "REASON_REQUIRED"), (error.Field, error.Code));
    }

    [Fact]
    public void Cancelled_policy_cannot_be_cancelled_again_or_endorsed()
    {
        var policy = Cancelled("2027-06-10");
        var count = policy.Movements.Count;

        var again = Assert.Throws<DomainException>(() => Cancelled("2027-07-01", policy));
        var endorse = Assert.Throws<DomainException>(() => policy.Endorse(800_000m, new DateOnly(2027, 7, 1), "More", Today, "a.b", Now));

        Assert.Equal(("POLICY_CANCELLED", 409), (again.Code, again.Status));
        Assert.Equal(("POLICY_CANCELLED", 409), (endorse.Code, endorse.Status));
        Assert.Equal(count, policy.Movements.Count);
    }

    [Fact]
    public void Expired_policy_cannot_be_cancelled()
    {
        var ex = Assert.Throws<DomainException>(() =>
            NewPolicy().Cancel(new DateOnly(2027, 12, 10), "Late", new DateOnly(2027, 12, 10), "a.b", Now));
        Assert.Equal("POLICY_EXPIRED", ex.Code);
    }
}
