using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Northgate.Contracts.Rating;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;
using Northgate.Domain.Reviews;
using Northgate.Domain.Time;

namespace Northgate.Api.Controllers;

[ApiController]
[Route("api/rating")]
public sealed class RatingController(IOptionsMonitor<ReviewRuleSettings> reviewRules, BusinessCalendar calendar) : ControllerBase
{
    [HttpGet("business-types")]
    public IEnumerable<BusinessTypeDto> BusinessTypes() =>
        Domain.Rating.BusinessTypes.All.Select(t => new BusinessTypeDto(t.Code.ToString(), t.Label, t.RatePerThousand));

    /// <summary>The start dates a new quote accepts, from the server's business date, so clients never compute it.</summary>
    [HttpGet("start-date-window")]
    public StartDateWindowDto StartDateWindow()
    {
        var today = calendar.Today;
        var (earliest, latest) = QuoteInput.StartWindow(today);
        return new StartDateWindowDto(today, earliest, latest);
    }

    [HttpGet("review-rules")]
    public ReviewRulesDto ReviewRules()
    {
        var rules = reviewRules.CurrentValue;
        return new ReviewRulesDto(rules.Enabled, rules.Version, rules.LargeSumInsuredThreshold,
            rules.HazardousTrades.Select(t => t.ToString()).ToList(), rules.HazardousTradeThreshold,
            ReviewRule.Describe(rules).Select(c => new ReviewConditionDto(c.Code, c.Description)).ToList());
    }
}
