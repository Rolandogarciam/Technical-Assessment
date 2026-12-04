namespace Northgate.Contracts.Quotes;

// Request fields are nullable so missing values reach the domain validator and get specific error codes.
public sealed record CreateQuoteRequest(string? BusinessName, string? BusinessType, decimal? InsuredValue, DateOnly? StartDate);

public sealed record ReviewQuoteRequest(string? Decision, string? Notes);

public sealed record RatingDto(
    decimal RatePerThousand,
    decimal BasePremium,
    bool LargeValueLoadingApplied,
    decimal LargeValueLoading,
    decimal CalculatedPremium,
    bool MinimumApplied,
    decimal AnnualPremium);

/// <summary>A quote. Enum-like fields are their names (e.g. <c>Restaurant</c>, <c>PendingReview</c>).</summary>
public sealed record QuoteResponse(
    string Id,
    string QuoteNumber,
    string BusinessName,
    string BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly EndDate,
    RatingDto Rating,
    decimal AnnualPremium,
    DateTime CreatedAt,
    DateOnly ValidUntil,
    string Status,
    string CreatedBy,
    string? PolicyId,
    string? PolicyNumber,
    QuoteReviewDto Review);

public sealed record ReviewReasonDto(string Code, string Message);

public sealed record QuoteReviewDto(bool Required, string? RuleVersion, IReadOnlyList<ReviewReasonDto> Reasons,
    string? Decision, string? ReviewedBy, DateTime? ReviewedAt, string? Notes);
