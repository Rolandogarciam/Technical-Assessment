using Microsoft.AspNetCore.Mvc;
using Northgate.Api.Policies;
using Northgate.Api.Quotes;
using Northgate.Contracts.Common;
using Northgate.Contracts.Policies;
using Northgate.Contracts.Quotes;

namespace Northgate.Api.Controllers;

[ApiController]
[Route("api/quotes")]
public sealed class QuotesController(QuoteService quotes, PolicyService policies) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Paged<QuoteResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<Paged<QuoteResponse>> List(string? status, string? search, int? page, int? pageSize, CancellationToken ct)
    {
        var result = await quotes.ListAsync(status, search, page, pageSize, ct);
        var today = quotes.Today;
        return new Paged<QuoteResponse>(result.Items.Select(q => q.ToResponse(today)).ToList(),
            result.Page, result.PageSize, result.TotalCount, result.TotalPages);
    }

    [HttpPost]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(CreateQuoteRequest request, CancellationToken ct)
    {
        var quote = await quotes.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = quote.Id }, quote.ToResponse(quotes.Today));
    }

    [HttpGet("{id}")]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<QuoteResponse> Get(string id, CancellationToken ct) =>
        (await quotes.GetAsync(id, ct)).ToResponse(quotes.Today);

    [HttpPost("{id}/review")]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<QuoteResponse> Review(string id, ReviewQuoteRequest request, CancellationToken ct) =>
        (await quotes.ReviewAsync(id, request, ct)).ToResponse(quotes.Today);

    [HttpPost("{id}/issue")]
    [ProducesResponseType<PolicyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Issue(string id, [FromBody] IssuePolicyRequest? request, CancellationToken ct)
    {
        var policy = await policies.IssueAsync(id, request, ct);
        return CreatedAtAction(nameof(PoliciesController.Get), "Policies", new { id = policy.Id }, policy.ToResponse(policies.Today));
    }
}
