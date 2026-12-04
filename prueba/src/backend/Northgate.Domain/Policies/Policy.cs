using Northgate.Domain.Errors;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;

namespace Northgate.Domain.Policies;

public enum PolicyStatus
{
    Active,
    Cancelled,
    Expired,
}

public enum PolicyEventType
{
    Issue,
    Endorsement,
    Cancellation,
}

public sealed class PolicyVersion
{
    private PolicyVersion() { }

    internal PolicyVersion(int number, PolicyEventType type, DateOnly effectiveDate, decimal insuredValue, decimal annualPremium, DateTime recordedAt, string recordedBy, string reason)
    {
        VersionNumber = number;
        Type = type;
        EffectiveDate = effectiveDate;
        InsuredValue = insuredValue;
        AnnualPremium = annualPremium;
        RecordedAt = recordedAt;
        RecordedBy = recordedBy;
        Reason = reason;
    }

    public int VersionNumber { get; private set; }
    public PolicyEventType Type { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public decimal InsuredValue { get; private set; }
    public decimal AnnualPremium { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public string RecordedBy { get; private set; } = default!;
    public string Reason { get; private set; } = default!;
}

public sealed class PremiumMovement
{
    private PremiumMovement() { }

    internal PremiumMovement(int sequence, PolicyEventType type, DateOnly effectiveDate, int daysRemaining, int totalTermDays,
        decimal annualPremiumBefore, decimal annualPremiumAfter, decimal amount, string performedBy, DateTime performedAt, string reason)
    {
        Sequence = sequence;
        Type = type;
        EffectiveDate = effectiveDate;
        DaysRemaining = daysRemaining;
        TotalTermDays = totalTermDays;
        AnnualPremiumBefore = annualPremiumBefore;
        AnnualPremiumAfter = annualPremiumAfter;
        Amount = amount;
        PerformedBy = performedBy;
        PerformedAt = performedAt;
        Reason = reason;
    }

    public int Sequence { get; private set; }
    public PolicyEventType Type { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public int DaysRemaining { get; private set; }
    public int TotalTermDays { get; private set; }
    public decimal AnnualPremiumBefore { get; private set; }
    public decimal AnnualPremiumAfter { get; private set; }
    public decimal Amount { get; private set; }
    public string PerformedBy { get; private set; } = default!;
    public DateTime PerformedAt { get; private set; }
    public string Reason { get; private set; } = default!;
}

public sealed class Policy
{
    private readonly List<PolicyVersion> _versions = [];
    private readonly List<PremiumMovement> _movements = [];

    private Policy() { }

    public string Id { get; private set; } = default!;
    public string PolicyNumber { get; private set; } = default!;
    public string QuoteId { get; private set; } = default!;
    public string QuoteNumber { get; private set; } = default!;
    public string BusinessName { get; private set; } = default!;
    public BusinessType BusinessType { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public string IssuedBy { get; private set; } = default!;
    public DateTime? CancelledAt { get; private set; }
    public DateOnly? CancellationEffectiveDate { get; private set; }

    // Optimistic concurrency token: bumped on every change so a stale save is detected instead of overwriting.
    public int Revision { get; private set; }

    public IReadOnlyList<PolicyVersion> Versions => _versions;
    public IReadOnlyList<PremiumMovement> Movements => _movements;

    public PolicyVersion CurrentVersion => _versions[^1];
    public decimal InsuredValue => CurrentVersion.InsuredValue;
    public int TotalTermDays => EndDate.DayNumber - StartDate.DayNumber + 1;
    public decimal NetPremium => _movements.Sum(m => m.Amount);

    public PolicyStatus StatusOn(DateOnly today) =>
        CancelledAt is not null ? PolicyStatus.Cancelled
        : today > EndDate ? PolicyStatus.Expired
        : PolicyStatus.Active;

    public decimal AnnualPremiumInForce => CancelledAt is not null ? 0m : CurrentVersion.AnnualPremium;

    public static Policy Issue(string id, string policyNumber, Quote quote, string agent, string reason, DateTime utcNow)
    {
        var policy = new Policy
        {
            Id = id,
            PolicyNumber = policyNumber,
            QuoteId = quote.Id,
            QuoteNumber = quote.QuoteNumber,
            BusinessName = quote.BusinessName,
            BusinessType = quote.BusinessType,
            StartDate = quote.StartDate,
            EndDate = quote.EndDate,
            IssuedAt = utcNow,
            IssuedBy = agent,
            Revision = 1,
        };

        policy._versions.Add(new PolicyVersion(1, PolicyEventType.Issue, quote.StartDate, quote.InsuredValue, quote.AnnualPremium, utcNow, agent, reason));
        policy._movements.Add(new PremiumMovement(1, PolicyEventType.Issue, quote.StartDate, policy.TotalTermDays, policy.TotalTermDays,
            0m, quote.AnnualPremium, quote.AnnualPremium, agent, utcNow, reason));
        return policy;
    }

    public static string DefaultIssueReason(Quote quote) => $"Policy issued from quote {quote.QuoteNumber}";

    public void Endorse(decimal? newInsuredValue, DateOnly? effectiveDate, string? reason, DateOnly today, string agent, DateTime utcNow)
    {
        EnsureActive(today, "endorsed");

        var errors = new List<FieldError>();
        InsuredValueRule.Check("newInsuredValue", newInsuredValue, errors);
        CheckEffectiveDate(effectiveDate, today, errors);
        var validReason = CollectReason(reason, errors);
        if (errors.Count > 0) throw new ValidationException(errors);

        var value = newInsuredValue!.Value;
        var effective = effectiveDate!.Value;
        if (value == InsuredValue)
            throw new DomainException("ENDORSEMENT_NO_CHANGE", 422, "Nothing to change.",
                string.Create(System.Globalization.CultureInfo.GetCultureInfo("en-IE"), $"Policy {PolicyNumber} is already insured for {value:N2}. Enter a different insured value."));

        var before = CurrentVersion.AnnualPremium;
        var after = RatingEngine.Rate(BusinessType, value).AnnualPremium;
        var daysRemaining = ProRata.DaysRemaining(effective, EndDate);

        _versions.Add(new PolicyVersion(_versions.Count + 1, PolicyEventType.Endorsement, effective, value, after, utcNow, agent, validReason));
        _movements.Add(new PremiumMovement(_movements.Count + 1, PolicyEventType.Endorsement, effective, daysRemaining, TotalTermDays,
            before, after, ProRata.Amount(after - before, daysRemaining, TotalTermDays), agent, utcNow, validReason));
        Revision++;
    }

    public void Cancel(DateOnly? effectiveDate, string? reason, DateOnly today, string agent, DateTime utcNow)
    {
        EnsureActive(today, "cancelled");

        var errors = new List<FieldError>();
        CheckEffectiveDate(effectiveDate, today, errors);
        var validReason = CollectReason(reason, errors);
        if (errors.Count > 0) throw new ValidationException(errors);

        var effective = effectiveDate!.Value;
        var inForce = CurrentVersion.AnnualPremium;
        var daysRemaining = ProRata.DaysRemaining(effective, EndDate);

        _versions.Add(new PolicyVersion(_versions.Count + 1, PolicyEventType.Cancellation, effective, InsuredValue, 0m, utcNow, agent, validReason));
        _movements.Add(new PremiumMovement(_movements.Count + 1, PolicyEventType.Cancellation, effective, daysRemaining, TotalTermDays,
            inForce, 0m, -ProRata.Amount(inForce, daysRemaining, TotalTermDays), agent, utcNow, validReason));
        CancelledAt = utcNow;
        CancellationEffectiveDate = effective;
        Revision++;
    }

    private void EnsureActive(DateOnly today, string action)
    {
        switch (StatusOn(today))
        {
            case PolicyStatus.Cancelled:
                throw new DomainException("POLICY_CANCELLED", 409, "The policy is cancelled.",
                    $"Policy {PolicyNumber} is cancelled and cannot be {action}.");
            case PolicyStatus.Expired:
                throw new DomainException("POLICY_EXPIRED", 409, "The policy has expired.",
                    $"Policy {PolicyNumber} ended on {EndDate:yyyy-MM-dd} and cannot be {action}.");
        }
    }

    // Today or later, inside the term, and not before the latest change so already-priced periods are never rewritten.
    private void CheckEffectiveDate(DateOnly? effectiveDate, DateOnly today, List<FieldError> errors)
    {
        const string field = "effectiveDate";
        if (effectiveDate is not { } date)
            errors.Add(new(field, "EFFECTIVE_DATE_REQUIRED", "Effective date is required."));
        else if (date < today)
            errors.Add(new(field, "EFFECTIVE_DATE_IN_PAST", $"Effective date must be today ({today:yyyy-MM-dd}) or later."));
        else if (date < StartDate || date > EndDate)
            errors.Add(new(field, "EFFECTIVE_DATE_OUTSIDE_TERM", $"Effective date must be within the policy term ({StartDate:yyyy-MM-dd} to {EndDate:yyyy-MM-dd})."));
        else if (date < CurrentVersion.EffectiveDate)
            errors.Add(new(field, "EFFECTIVE_DATE_BEFORE_LAST_CHANGE",
                $"Effective date cannot be before the latest change, effective {CurrentVersion.EffectiveDate:yyyy-MM-dd}."));
    }

    private static string CollectReason(string? reason, List<FieldError> errors)
    {
        try
        {
            return Errors.Reason.Validate(reason, fallback: null);
        }
        catch (ValidationException ex)
        {
            errors.AddRange(ex.Errors);
            return "";
        }
    }
}
