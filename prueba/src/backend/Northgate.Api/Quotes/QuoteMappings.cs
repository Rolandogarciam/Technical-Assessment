using Northgate.Contracts.Quotes;
using Northgate.Domain.Quotes;

namespace Northgate.Api.Quotes;

/// <summary>Domain quote → wire contract. Status is derived for the given business date.</summary>
public static class QuoteMappings
{
    public static QuoteResponse ToResponse(this Quote q, DateOnly today) => new(
        q.Id, q.QuoteNumber, q.BusinessName, q.BusinessType.ToString(), q.InsuredValue, q.StartDate, q.EndDate,
        new RatingDto(q.Rating.RatePerThousand, q.Rating.BasePremium, q.Rating.LargeValueLoadingApplied,
            q.Rating.LargeValueLoading, q.Rating.CalculatedPremium, q.Rating.MinimumApplied, q.Rating.AnnualPremium),
        q.AnnualPremium, q.CreatedAt, q.ValidUntil, q.StatusOn(today).ToString(), q.CreatedBy, q.PolicyId, q.PolicyNumber,
        new QuoteReviewDto(q.ReviewRequired, q.ReviewRuleVersion, q.ReviewReasons.Select(r => new ReviewReasonDto(r.Code, r.Message)).ToList(),
            q.ReviewDecision?.ToString(), q.ReviewedBy, q.ReviewedAt, q.ReviewNotes));
}
