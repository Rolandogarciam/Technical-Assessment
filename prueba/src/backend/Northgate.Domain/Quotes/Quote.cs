using Northgate.Domain.Errors;
using Northgate.Domain.Rating;
using Northgate.Domain.Reviews;

namespace Northgate.Domain.Quotes;

public enum QuoteStatus
{
    Valid,
    PendingReview,
    Approved,
    Rejected,
    Expired,
    Issued,
}

public enum ReviewDecision
{
    Approved,
    Rejected,
}

public sealed class Quote
{
    public const int ValidityDays = 30;
    public const int NotesMinLength = 3;
    public const int NotesMaxLength = 300;

    private readonly List<ReviewReason> _reviewReasons = [];

    private Quote() { }

    public string Id { get; private set; } = default!;
    public string QuoteNumber { get; private set; } = default!;
    public string BusinessName { get; private set; } = default!;
    public BusinessType BusinessType { get; private set; }
    public decimal InsuredValue { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public RatingResult Rating { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }
    public DateOnly ValidUntil { get; private set; }
    public string CreatedBy { get; private set; } = default!;
    public string? PolicyId { get; private set; }
    public string? PolicyNumber { get; private set; }

    public bool ReviewRequired { get; private set; }
    public string? ReviewRuleVersion { get; private set; }
    public IReadOnlyList<ReviewReason> ReviewReasons => _reviewReasons;
    public ReviewDecision? ReviewDecision { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewNotes { get; private set; }

    public decimal AnnualPremium => Rating.AnnualPremium;

    public static Quote Create(
        string id,
        string quoteNumber,
        QuoteInput input,
        DateOnly today,
        DateTime utcNow,
        string createdBy,
        ReviewEvaluation? review = null)
    {
        review ??= ReviewEvaluation.NotRequired;
        var quote = new Quote
        {
            Id = id,
            QuoteNumber = quoteNumber,
            BusinessName = input.BusinessName,
            BusinessType = input.BusinessType,
            InsuredValue = input.InsuredValue,
            StartDate = input.StartDate,
            EndDate = PolicyTerm.EndDate(input.StartDate),
            Rating = RatingEngine.Rate(input.BusinessType, input.InsuredValue),
            CreatedAt = utcNow,
            ValidUntil = today.AddDays(ValidityDays),
            CreatedBy = createdBy,
            ReviewRequired = review.Required,
            ReviewRuleVersion = review.RuleVersion,
        };
        quote._reviewReasons.AddRange(review.Reasons);
        return quote;
    }

    public QuoteStatus StatusOn(DateOnly today) =>
        PolicyId is not null ? QuoteStatus.Issued
        : ReviewDecision == Quotes.ReviewDecision.Rejected ? QuoteStatus.Rejected
        : today > ValidUntil ? QuoteStatus.Expired
        : ReviewRequired && ReviewDecision is null ? QuoteStatus.PendingReview
        : ReviewDecision == Quotes.ReviewDecision.Approved ? QuoteStatus.Approved
        : QuoteStatus.Valid;

    public void Review(string? decision, string? notes, string agent, DateOnly today, DateTime utcNow)
    {
        if (PolicyId is not null)
            throw new DomainException("QUOTE_ALREADY_ISSUED", 409, "The quote was already issued.", $"Quote {QuoteNumber} is already policy {PolicyNumber}.");
        if (!ReviewRequired)
            throw new DomainException("QUOTE_REVIEW_NOT_REQUIRED", 409, "This quote does not need review.",
                $"Quote {QuoteNumber} did not meet any review condition and can be issued directly.");
        if (ReviewDecision is not null)
            throw new DomainException("QUOTE_ALREADY_REVIEWED", 409, "This quote was already reviewed.",
                $"Quote {QuoteNumber} was {ReviewDecision.ToString()!.ToLowerInvariant()} by {ReviewedBy}.");
        if (today > ValidUntil)
            throw new DomainException("QUOTE_EXPIRED", 422, "The quote has expired.",
                $"Quote {QuoteNumber} was valid until {ValidUntil:yyyy-MM-dd} and can no longer be reviewed.");

        var errors = new List<FieldError>();
        Quotes.ReviewDecision? parsed = decision?.Trim().ToLowerInvariant() switch
        {
            "approve" => Quotes.ReviewDecision.Approved,
            "reject" => Quotes.ReviewDecision.Rejected,
            _ => null,
        };
        if (string.IsNullOrWhiteSpace(decision))
            errors.Add(new("decision", "DECISION_REQUIRED", "Choose Approve or Reject."));
        else if (parsed is null)
            errors.Add(new("decision", "DECISION_UNKNOWN", "Decision must be Approve or Reject."));
        var trimmedNotes = notes?.Trim() ?? "";
        if (trimmedNotes.Length is < NotesMinLength or > NotesMaxLength)
            errors.Add(new("notes", "NOTES_LENGTH", $"Notes must be between {NotesMinLength} and {NotesMaxLength} characters."));
        if (errors.Count > 0) throw new ValidationException(errors);

        if (string.Equals(agent, CreatedBy, StringComparison.OrdinalIgnoreCase))
            throw new DomainException("REVIEW_BY_CREATOR", 422, "A second agent must review this quote.",
                $"{agent} created quote {QuoteNumber}, so another agent has to review it.");

        ReviewDecision = parsed;
        ReviewedBy = agent;
        ReviewedAt = utcNow;
        ReviewNotes = trimmedNotes;
    }

    public void MarkIssued(string policyId, string policyNumber)
    {
        PolicyId = policyId;
        PolicyNumber = policyNumber;
    }
}
