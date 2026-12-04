using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Northgate.Api.Agents;
using Northgate.Api.Common;
using Northgate.Contracts.Common;
using Northgate.Contracts.Policies;
using Northgate.Persistence;
using Northgate.Domain.Errors;
using Northgate.Domain.Policies;
using Northgate.Domain.Quotes;
using Northgate.Domain.Time;

namespace Northgate.Api.Policies;

public sealed class PolicyService(NorthgateDbContext db, SequenceGenerator sequences, BusinessCalendar calendar, AgentContext agents)
{
    public DateOnly Today => calendar.Today;

    public async Task<Policy> IssueAsync(string quoteId, IssuePolicyRequest? request, CancellationToken ct)
    {
        var agent = agents.RequireAgent();
        var today = calendar.Today;
        var quote = await db.Quotes.FirstOrDefaultAsync(q => q.Id == quoteId, ct)
            ?? throw new NotFoundException("QUOTE_NOT_FOUND", $"No quote has id '{quoteId}'.");

        switch (quote.StatusOn(today))
        {
            case QuoteStatus.Issued:
                throw AlreadyIssued(quote);
            case QuoteStatus.Expired:
                throw new DomainException("QUOTE_EXPIRED", 422, "The quote has expired.",
                    $"Quote {quote.QuoteNumber} was valid until {quote.ValidUntil:yyyy-MM-dd}. Create a new quote to price this business again.");
            case QuoteStatus.PendingReview:
                throw new DomainException("QUOTE_REVIEW_PENDING", 409, "The quote needs review first.",
                    $"Quote {quote.QuoteNumber} meets a review condition and must be approved by another agent before it can be issued.");
            case QuoteStatus.Rejected:
                throw new DomainException("QUOTE_REJECTED", 422, "The quote was rejected.",
                    $"Quote {quote.QuoteNumber} was rejected in review by {quote.ReviewedBy} and cannot be issued.");
        }

        var reason = Reason.Validate(request?.Reason, Policy.DefaultIssueReason(quote));
        var sequence = await sequences.NextAsync($"policy-{today.Year}", ct);
        var policy = Policy.Issue(DocumentIds.New(), $"P-{today.Year}-{sequence:D6}", quote, agent, reason, calendar.UtcNow);

        db.Policies.Add(policy);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (MongoErrors.IsDuplicateKey(ex))
        {
            // Another request issued this quote first; the unique index on QuoteId kept it to one policy.
            db.Entry(policy).State = EntityState.Detached;
            await LinkQuoteToExistingPolicyAsync(quote, ct);
            throw AlreadyIssued(quote);
        }

        quote.MarkIssued(policy.Id, policy.PolicyNumber);
        await db.SaveChangesAsync(ct);
        return policy;
    }

    public async Task<Policy> EndorseAsync(string id, EndorsePolicyRequest request, CancellationToken ct)
    {
        var agent = agents.RequireAgent();
        var policy = await GetAsync(id, ct);
        policy.Endorse(request.NewInsuredValue, request.EffectiveDate, request.Reason, calendar.Today, agent, calendar.UtcNow);
        await db.SaveChangesAsync(ct);
        return policy;
    }

    public async Task<Policy> CancelAsync(string id, CancelPolicyRequest request, CancellationToken ct)
    {
        var agent = agents.RequireAgent();
        var policy = await GetAsync(id, ct);
        policy.Cancel(request.EffectiveDate, request.Reason, calendar.Today, agent, calendar.UtcNow);
        await db.SaveChangesAsync(ct);
        return policy;
    }

    public async Task<Paged<Policy>> SearchAsync(string? search, string? status, int? page, int? pageSize, CancellationToken ct)
    {
        var errors = new List<FieldError>();
        var statusFilter = EnumFilter.Parse<PolicyStatus>(status, "status", errors);
        var paging = PageRequest.From(page, pageSize, errors);
        if (errors.Count > 0) throw new ValidationException(errors);

        // Mirrors Policy.StatusOn so the list and the policy screen always agree.
        var today = calendar.Today;
        var query = db.Policies.AsNoTracking();
        query = statusFilter switch
        {
            PolicyStatus.Cancelled => query.Where(p => p.CancelledAt != null),
            PolicyStatus.Active => query.Where(p => p.CancelledAt == null && p.EndDate >= today),
            PolicyStatus.Expired => query.Where(p => p.CancelledAt == null && p.EndDate < today),
            _ => query,
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = new Regex(Regex.Escape(search.Trim()), RegexOptions.IgnoreCase);
            query = query.Where(p => pattern.IsMatch(p.PolicyNumber) || pattern.IsMatch(p.BusinessName));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(p => p.IssuedAt).Skip(paging.Skip).Take(paging.PageSize).ToListAsync(ct);
        return paging.ToPaged(items, total);
    }

    public async Task<Policy> GetAsync(string id, CancellationToken ct) =>
        await db.Policies.FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException("POLICY_NOT_FOUND", $"No policy has id '{id}'.");

    private async Task LinkQuoteToExistingPolicyAsync(Quote quote, CancellationToken ct)
    {
        var existing = await db.Policies.AsNoTracking().FirstOrDefaultAsync(p => p.QuoteId == quote.Id, ct);
        if (existing is null || quote.PolicyId is not null) return;
        quote.MarkIssued(existing.Id, existing.PolicyNumber);
        await db.SaveChangesAsync(ct);
    }

    private static DomainException AlreadyIssued(Quote quote) =>
        new("QUOTE_ALREADY_ISSUED", 409, "The quote was already issued.",
            quote.PolicyNumber is null
                ? $"Quote {quote.QuoteNumber} has already become a policy. A quote becomes at most one policy."
                : $"Quote {quote.QuoteNumber} has already become policy {quote.PolicyNumber}. A quote becomes at most one policy.");
}
