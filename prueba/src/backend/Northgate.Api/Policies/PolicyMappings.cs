using Northgate.Contracts.Policies;
using Northgate.Domain.Policies;

namespace Northgate.Api.Policies;

/// <summary>Domain policy → wire contracts. Status is derived for the given business date.</summary>
public static class PolicyMappings
{
    public static PolicyResponse ToResponse(this Policy p, DateOnly today) => new(
        p.Id, p.PolicyNumber, p.QuoteId, p.QuoteNumber, p.BusinessName, p.BusinessType.ToString(), p.StartDate, p.EndDate, p.TotalTermDays,
        p.StatusOn(today).ToString(), p.InsuredValue, p.AnnualPremiumInForce, p.NetPremium, p.IssuedAt, p.IssuedBy, CancellationOf(p),
        p.Versions.OrderBy(v => v.VersionNumber)
            .Select(v => new PolicyVersionDto(v.VersionNumber, v.Type.ToString(), v.EffectiveDate, v.InsuredValue, v.AnnualPremium,
                v.RecordedAt, v.RecordedBy, v.Reason)).ToList(),
        MovementsWithRunningTotal(p));

    public static PolicySummary ToSummary(this Policy p, DateOnly today) => new(
        p.Id, p.PolicyNumber, p.BusinessName, p.BusinessType.ToString(), p.StartDate, p.EndDate, p.StatusOn(today).ToString(),
        p.InsuredValue, p.AnnualPremiumInForce, p.IssuedAt);

    private static List<PremiumMovementDto> MovementsWithRunningTotal(Policy p)
    {
        var running = 0m;
        return p.Movements.OrderBy(m => m.Sequence).Select(m =>
        {
            running += m.Amount;
            return new PremiumMovementDto(m.Sequence, m.Type.ToString(), m.EffectiveDate, m.DaysRemaining, m.TotalTermDays,
                m.AnnualPremiumBefore, m.AnnualPremiumAfter, m.Amount, running, m.PerformedBy, m.PerformedAt, m.Reason);
        }).ToList();
    }

    private static CancellationDto? CancellationOf(Policy p) =>
        p.Movements.LastOrDefault(m => m.Type == PolicyEventType.Cancellation) is { } m
            ? new CancellationDto(m.EffectiveDate, m.Amount, m.PerformedAt, m.PerformedBy, m.Reason)
            : null;
}
