using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Northgate.Domain.Reviews;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class ReviewApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private HttpClient Reviewer()
    {
        var client = factory.CreateClient().WithoutAgent();
        client.DefaultRequestHeaders.Add("X-Agent-Id", "ana.garcia");
        return client;
    }

    private Task<JsonElement> PendingQuoteAsync() =>
        _client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(name: "Taller Ruiz", type: "Workshop", value: 800_000m));

    [Fact]
    public async Task Quote_needing_review_shows_why()
    {
        var quote = await PendingQuoteAsync();

        Assert.Equal("PendingReview", quote.GetProperty("status").GetString());
        var review = quote.GetProperty("review");
        Assert.True(review.GetProperty("required").GetBoolean());
        Assert.Equal("2026-12", review.GetProperty("ruleVersion").GetString());
        var reason = Assert.Single(review.GetProperty("reasons").EnumerateArray());
        Assert.Equal("HAZARDOUS_TRADE", reason.GetProperty("code").GetString());
        Assert.Contains("750,000.00", reason.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, review.GetProperty("decision").ValueKind);
    }

    [Fact]
    public async Task Ordinary_quote_needs_no_review()
    {
        var quote = await _client.CreateQuoteAsync();
        Assert.Equal("Valid", quote.GetProperty("status").GetString());
        Assert.False(quote.GetProperty("review").GetProperty("required").GetBoolean());
    }

    [Fact]
    public async Task Pending_quote_cannot_be_issued_until_approved_by_another_agent()
    {
        var quote = await PendingQuoteAsync();

        await IsProblem(await _client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { }), HttpStatusCode.Conflict, "QUOTE_REVIEW_PENDING");
        await IsProblem(await _client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/review", new { decision = "Approve", notes = "My own quote" }),
            (HttpStatusCode)422, "REVIEW_BY_CREATOR");

        var reviewed = await Reviewer().PostAsJsonAsync($"/api/quotes/{quote.Id()}/review", new { decision = "Approve", notes = "Sprinklers verified" });
        Assert.Equal(HttpStatusCode.OK, reviewed.StatusCode);
        var body = await reviewed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", body.GetProperty("status").GetString());
        Assert.Equal("ana.garcia", body.GetProperty("review").GetProperty("reviewedBy").GetString());
        Assert.Equal("Sprinklers verified", body.GetProperty("review").GetProperty("notes").GetString());

        await IsProblem(await Reviewer().PostAsJsonAsync($"/api/quotes/{quote.Id()}/review", new { decision = "Reject", notes = "Second thoughts" }),
            HttpStatusCode.Conflict, "QUOTE_ALREADY_REVIEWED");

        var policy = await _client.IssueAsync(quote.Id());
        Assert.Equal(3960.00m, policy.GetProperty("annualPremiumInForce").GetDecimal());
    }

    [Fact]
    public async Task Rejected_quote_cannot_be_issued()
    {
        var quote = await PendingQuoteAsync();
        await Reviewer().PostAsJsonAsync($"/api/quotes/{quote.Id()}/review", new { decision = "Reject", notes = "No fire protection" });

        await IsProblem(await _client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { }), (HttpStatusCode)422, "QUOTE_REJECTED");
        var read = await _client.GetFromJsonAsync<JsonElement>($"/api/quotes/{quote.Id()}");
        Assert.Equal("Rejected", read.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Review_input_and_preconditions()
    {
        var pending = await PendingQuoteAsync();
        var problem = await IsProblem(await Reviewer().PostAsJsonAsync($"/api/quotes/{pending.Id()}/review", new { decision = "Maybe", notes = "ok" }),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["DECISION_UNKNOWN"], FieldCodes(problem, "decision"));
        Assert.Equal(["NOTES_LENGTH"], FieldCodes(problem, "notes"));

        var ordinary = await _client.CreateQuoteAsync();
        await IsProblem(await Reviewer().PostAsJsonAsync($"/api/quotes/{ordinary.Id()}/review", new { decision = "Approve", notes = "Not needed" }),
            HttpStatusCode.Conflict, "QUOTE_REVIEW_NOT_REQUIRED");
        await IsProblem(await Reviewer().PostAsJsonAsync("/api/quotes/6750a1c2e4b0a1b2c3d4e5f6/review", new { decision = "Approve", notes = "Missing" }),
            HttpStatusCode.NotFound, "QUOTE_NOT_FOUND");
    }

    [Fact]
    public async Task List_filters_by_review_status()
    {
        var pending = await PendingQuoteAsync();
        var approved = await PendingQuoteAsync();
        await Reviewer().PostAsJsonAsync($"/api/quotes/{approved.Id()}/review", new { decision = "Approve", notes = "Checked" });

        string[] Ids(JsonElement page) => page.GetProperty("items").EnumerateArray().Select(q => q.Id()).ToArray();
        var pendingList = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?status=PendingReview&pageSize=50");
        var approvedList = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?status=Approved&pageSize=50");
        var validList = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?status=Valid&pageSize=50");

        Assert.Contains(pending.Id(), Ids(pendingList));
        Assert.DoesNotContain(approved.Id(), Ids(pendingList));
        Assert.Contains(approved.Id(), Ids(approvedList));
        Assert.DoesNotContain(pending.Id(), Ids(validList));
        Assert.All(pendingList.GetProperty("items").EnumerateArray(), q => Assert.Equal("PendingReview", q.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Active_rule_is_published()
    {
        var rules = await _client.GetFromJsonAsync<JsonElement>("/api/rating/review-rules");
        Assert.True(rules.GetProperty("enabled").GetBoolean());
        Assert.Equal(1000000m, rules.GetProperty("largeSumInsuredThreshold").GetDecimal());
        Assert.Equal(["Restaurant", "Workshop"], rules.GetProperty("hazardousTrades").EnumerateArray().Select(t => t.GetString()));
        Assert.Equal(["LARGE_SUM_INSURED", "HAZARDOUS_TRADE"], rules.GetProperty("conditions").EnumerateArray().Select(c => c.GetProperty("code").GetString()));
    }
}

public class ReviewRuleChangeApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Changed_rule_applies_to_new_quotes_only()
    {
        var client = factory.CreateClient();
        var before = await client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(type: "Office", value: 600_000m));
        Assert.Equal("Valid", before.GetProperty("status").GetString());

        var config = factory.Services.GetRequiredService<IConfiguration>();
        config["QuoteReview:LargeSumInsuredThreshold"] = "500000";
        config["QuoteReview:Version"] = "2027-01";
        // Simulates the reload ASP.NET performs when appsettings.json changes.
        factory.Services.GetRequiredService<IOptionsMonitorCache<ReviewRuleSettings>>().Clear();

        var after = await client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(type: "Office", value: 600_000m));
        Assert.Equal("PendingReview", after.GetProperty("status").GetString());
        Assert.Equal("2027-01", after.GetProperty("review").GetProperty("ruleVersion").GetString());

        var reread = await client.GetFromJsonAsync<JsonElement>($"/api/quotes/{before.Id()}");
        Assert.Equal("Valid", reread.GetProperty("status").GetString());
        Assert.Equal("2026-12", reread.GetProperty("review").GetProperty("ruleVersion").GetString());
    }
}
