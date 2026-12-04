using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Northgate.Api.Agents;
using Northgate.Api.Common;
using Northgate.Contracts.Common;
using Northgate.Contracts.Quotes;
using Northgate.Persistence;
using Northgate.Domain.Errors;
using Northgate.Domain.Quotes;
using Northgate.Domain.Reviews;
using Northgate.Domain.Time;

namespace Northgate.Api.Quotes;

public sealed class QuoteService(NorthgateDbContext db, SequenceGenerator sequences, BusinessCalendar calendar, AgentContext agents,
    IOptionsMonitor<ReviewRuleSettings> reviewRules)
{
    public DateOnly Today => calendar.Today;

    public async Task<Quote> CreateAsync(CreateQuoteRequest request, CancellationToken ct)
    {
        var agent = agents.RequireAgent();
        var today = calendar.Today;
        var input = QuoteInput.Validate(request.BusinessName, request.BusinessType, request.InsuredValue, request.StartDate, today);
        var sequence = await sequences.NextAsync($"quote-{today.Year}", ct);
        var review = ReviewRule.Evaluate(input.BusinessType, input.InsuredValue, reviewRules.CurrentValue);
        var quote = Quote.Create(DocumentIds.New(), $"Q-{today.Year}-{sequence:D6}", input, today, calendar.UtcNow, agent, review);

        db.Quotes.Add(quote);
        await db.SaveChangesAsync(ct);
        return quote;
    }

    public async Task<Quote> ReviewAsync(string id, ReviewQuoteRequest request, CancellationToken ct)
    {
        var agent = agents.RequireAgent();
        var quote = await GetAsync(id, ct);
        quote.Review(request.Decision, request.Notes, agent, calendar.Today, calendar.UtcNow);
        await db.SaveChangesAsync(ct);
        return quote;
    }

    public async Task<Quote> GetAsync(string id, CancellationToken ct) =>
        await db.Quotes.FirstOrDefaultAsync(q => q.Id == id, ct)
        ?? throw new NotFoundException("QUOTE_NOT_FOUND", $"No quote has id '{id}'.");

    public async Task<Paged<Quote>> ListAsync(string? status, string? search, int? page, int? pageSize, CancellationToken ct)
    {
        var errors = new List<FieldError>();
        var statusFilter = EnumFilter.Parse<QuoteStatus>(status, "status", errors);
        var paging = PageRequest.From(page, pageSize, errors);
        if (errors.Count > 0) throw new ValidationException(errors);

        var today = calendar.Today;
        var query = db.Quotes.AsNoTracking();
        // Mirrors Quote.StatusOn precedence: Issued > Rejected > Expired > PendingReview > Approved > Valid.
        ReviewDecision? rejected = ReviewDecision.Rejected;
        ReviewDecision? approved = ReviewDecision.Approved;
        query = statusFilter switch
        {
            QuoteStatus.Issued => query.Where(q => q.PolicyId != null),
            QuoteStatus.Rejected => query.Where(q => q.PolicyId == null && q.ReviewDecision == rejected),
            QuoteStatus.Expired => query.Where(q => q.PolicyId == null && q.ReviewDecision != rejected && q.ValidUntil < today),
            QuoteStatus.PendingReview => query.Where(q => q.PolicyId == null && q.ReviewRequired && q.ReviewDecision == null && q.ValidUntil >= today),
            QuoteStatus.Approved => query.Where(q => q.PolicyId == null && q.ReviewDecision == approved && q.ValidUntil >= today),
            QuoteStatus.Valid => query.Where(q => q.PolicyId == null && !q.ReviewRequired && q.ValidUntil >= today),
            _ => query,
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = new Regex(Regex.Escape(search.Trim()), RegexOptions.IgnoreCase);
            query = query.Where(q => pattern.IsMatch(q.QuoteNumber) || pattern.IsMatch(q.BusinessName));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(q => q.CreatedAt).Skip(paging.Skip).Take(paging.PageSize).ToListAsync(ct);
        return paging.ToPaged(items, total);
    }
}
