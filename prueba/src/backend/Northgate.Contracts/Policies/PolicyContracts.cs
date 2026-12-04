namespace Northgate.Contracts.Policies;

public sealed record IssuePolicyRequest(string? Reason);

public sealed record EndorsePolicyRequest(decimal? NewInsuredValue, DateOnly? EffectiveDate, string? Reason);

public sealed record CancelPolicyRequest(DateOnly? EffectiveDate, string? Reason);

public sealed record CancellationDto(DateOnly EffectiveDate, decimal Refund, DateTime CancelledAt, string CancelledBy, string Reason);

public sealed record PolicyVersionDto(int VersionNumber, string Type, DateOnly EffectiveDate, decimal InsuredValue,
    decimal AnnualPremium, DateTime RecordedAt, string RecordedBy, string Reason);

public sealed record PremiumMovementDto(int Sequence, string Type, DateOnly EffectiveDate, int DaysRemaining, int TotalTermDays,
    decimal AnnualPremiumBefore, decimal AnnualPremiumAfter, decimal Amount, decimal RunningNetPremium, string PerformedBy, DateTime PerformedAt, string Reason);

/// <summary>A policy with its full history. Enum-like fields are their names (e.g. <c>Active</c>, <c>Endorsement</c>).</summary>
public sealed record PolicyResponse(
    string Id,
    string PolicyNumber,
    string QuoteId,
    string QuoteNumber,
    string BusinessName,
    string BusinessType,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalTermDays,
    string Status,
    decimal InsuredValue,
    decimal AnnualPremiumInForce,
    decimal NetPremium,
    DateTime IssuedAt,
    string IssuedBy,
    CancellationDto? Cancellation,
    IReadOnlyList<PolicyVersionDto> Versions,
    IReadOnlyList<PremiumMovementDto> Movements);

public sealed record PolicySummary(
    string Id,
    string PolicyNumber,
    string BusinessName,
    string BusinessType,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    decimal InsuredValue,
    decimal AnnualPremiumInForce,
    DateTime IssuedAt);
