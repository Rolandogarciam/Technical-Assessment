using Microsoft.AspNetCore.Mvc;
using Northgate.Api.Errors;
using Northgate.Api.Policies;
using Northgate.Contracts.Common;
using Northgate.Contracts.Policies;

namespace Northgate.Api.Controllers;

[ApiController]
[Route("api/policies")]
public sealed class PoliciesController(PolicyService policies) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Paged<PolicySummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<Paged<PolicySummary>> Search(string? search, string? status, int? page, int? pageSize, CancellationToken ct)
    {
        var result = await policies.SearchAsync(search, status, page, pageSize, ct);
        var today = policies.Today;
        return new Paged<PolicySummary>(result.Items.Select(p => p.ToSummary(today)).ToList(),
            result.Page, result.PageSize, result.TotalCount, result.TotalPages);
    }

    [HttpGet("{id}")]
    [ProducesResponseType<PolicyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<PolicyResponse> Get(string id, CancellationToken ct) =>
        (await policies.GetAsync(id, ct)).ToResponse(policies.Today);

    [HttpPost("{id}/endorsements")]
    [ProducesResponseType<PolicyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Endorse(string id, EndorsePolicyRequest request, CancellationToken ct)
    {
        var policy = await policies.EndorseAsync(id, request, ct);
        return CreatedAtAction(nameof(Get), new { id = policy.Id }, policy.ToResponse(policies.Today));
    }

    [HttpPost("{id}/cancellation")]
    [ProducesResponseType<PolicyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Cancel(string id, CancelPolicyRequest request, CancellationToken ct)
    {
        var policy = await policies.CancelAsync(id, request, ct);
        return CreatedAtAction(nameof(Get), new { id = policy.Id }, policy.ToResponse(policies.Today));
    }

    // Movements are append-only (NFR1): make the refusal explicit instead of a bare 404.
    [AcceptVerbs("PUT", "PATCH", "DELETE")]
    [Route("{id}/movements")]
    [Route("{id}/movements/{**rest}")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public IActionResult MovementsAreImmutable() =>
        new ObjectResult(Problems.Create(HttpContext, 405, "METHOD_NOT_ALLOWED", "Premium movements cannot be changed.",
            "Premium movements are an append-only record. Record a new endorsement or cancellation instead."))
        { StatusCode = 405, ContentTypes = { Problems.ContentType } };
}
