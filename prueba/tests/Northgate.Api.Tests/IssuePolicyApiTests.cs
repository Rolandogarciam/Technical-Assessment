using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Persistence;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class IssuePolicyApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Issues_policy_with_quote_premium_and_issue_movement()
    {
        var quote = await _client.CreateQuoteAsync();

        var response = await _client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"/api/policies/{policy.Id()}", response.Headers.Location?.AbsolutePath);
        Assert.Matches(@"^P-2026-\d{6}$", policy.GetProperty("policyNumber").GetString());
        Assert.Equal("Active", policy.GetProperty("status").GetString());
        Assert.Equal(2244.00m, policy.GetProperty("annualPremiumInForce").GetDecimal());
        Assert.Equal(2244.00m, policy.GetProperty("netPremium").GetDecimal());
        Assert.Equal("2026-12-10", policy.GetProperty("startDate").GetString());
        Assert.Equal("2027-12-09", policy.GetProperty("endDate").GetString());
        Assert.Equal(ApiFactory.Agent, policy.GetProperty("issuedBy").GetString());

        var movement = Assert.Single(policy.GetProperty("movements").EnumerateArray());
        Assert.Equal(1, movement.GetProperty("sequence").GetInt32());
        Assert.Equal("Issue", movement.GetProperty("type").GetString());
        Assert.Equal("2026-12-10", movement.GetProperty("effectiveDate").GetString());
        Assert.Equal(2244.00m, movement.GetProperty("amount").GetDecimal());
        Assert.Equal(365, movement.GetProperty("daysRemaining").GetInt32());
        Assert.Equal(365, movement.GetProperty("totalTermDays").GetInt32());
        Assert.Equal(ApiFactory.Agent, movement.GetProperty("performedBy").GetString());
        Assert.Equal(ApiFactory.Now.UtcDateTime, movement.GetProperty("performedAt").GetDateTime().ToUniversalTime());
        Assert.Equal($"Policy issued from quote {quote.GetProperty("quoteNumber").GetString()}", movement.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Quote_shows_issued_status_and_policy()
    {
        var quote = await _client.CreateQuoteAsync();
        var policy = await _client.IssueAsync(quote.Id());

        var read = await _client.GetFromJsonAsync<JsonElement>($"/api/quotes/{quote.Id()}");

        Assert.Equal("Issued", read.GetProperty("status").GetString());
        Assert.Equal(policy.Id(), read.GetProperty("policyId").GetString());
        Assert.Equal(policy.GetProperty("policyNumber").GetString(), read.GetProperty("policyNumber").GetString());
    }

    [Fact]
    public async Task Custom_reason_is_recorded()
    {
        var quote = await _client.CreateQuoteAsync();
        var policy = await _client.IssueAsync(quote.Id(), new { reason = "Client signed on site" });

        Assert.Equal("Client signed on site", policy.GetProperty("movements")[0].GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Reason_too_short_is_400()
    {
        var quote = await _client.CreateQuoteAsync();
        var problem = await IsProblem(await _client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { reason = "ok" }), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["REASON_LENGTH"], FieldCodes(problem, "reason"));
    }

    [Fact]
    public async Task Issue_without_body_is_accepted()
    {
        var quote = await _client.CreateQuoteAsync();
        var response = await _client.PostAsync($"/api/quotes/{quote.Id()}/issue", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Issue_requires_agent()
    {
        var quote = await _client.CreateQuoteAsync();
        var problem = await IsProblem(await factory.CreateClient().WithoutAgent().PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { }),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["AGENT_REQUIRED"], FieldCodes(problem, "X-Agent-Id"));
    }

    [Fact]
    public async Task Second_issue_is_409_and_policy_unchanged()
    {
        var quote = await _client.CreateQuoteAsync();
        var policy = await _client.IssueAsync(quote.Id());

        var problem = await IsProblem(await _client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { }), HttpStatusCode.Conflict, "QUOTE_ALREADY_ISSUED");
        Assert.Contains(policy.GetProperty("policyNumber").GetString()!, problem.GetProperty("detail").GetString());

        var reread = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{policy.Id()}");
        Assert.Equal(policy.GetRawText(), reread.GetRawText());
    }

    [Fact]
    public async Task Parallel_issue_creates_exactly_one_policy()
    {
        var quote = await _client.CreateQuoteAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            factory.CreateClient().PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { })));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NorthgateDbContext>();
        Assert.Equal(1, await db.Policies.CountAsync(p => p.QuoteId == quote.Id()));
        var read = await _client.GetFromJsonAsync<JsonElement>($"/api/quotes/{quote.Id()}");
        Assert.Equal("Issued", read.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Unknown_quote_is_404()
    {
        await IsProblem(await _client.PostAsJsonAsync("/api/quotes/6750a1c2e4b0a1b2c3d4e5f6/issue", new { }), HttpStatusCode.NotFound, "QUOTE_NOT_FOUND");
    }

    [Fact]
    public async Task Unknown_policy_is_404()
    {
        await IsProblem(await _client.GetAsync("/api/policies/6750a1c2e4b0a1b2c3d4e5f6"), HttpStatusCode.NotFound, "POLICY_NOT_FOUND");
    }

    [Theory]
    [InlineData("DELETE", "/movements/1")]
    [InlineData("PUT", "/movements/1")]
    [InlineData("PATCH", "/movements")]
    public async Task Movements_cannot_be_changed(string method, string path)
    {
        var policy = await _client.IssueAsync((await _client.CreateQuoteAsync()).Id());

        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), $"/api/policies/{policy.Id()}{path}")
        {
            Content = JsonContent.Create(new { amount = 0 }),
        });

        await IsProblem(response, HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");
        var reread = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{policy.Id()}");
        Assert.Equal(policy.GetProperty("movements").GetRawText(), reread.GetProperty("movements").GetRawText());
    }

    [Fact]
    public async Task Stale_policy_save_is_refused()
    {
        var policy = await _client.IssueAsync((await _client.CreateQuoteAsync()).Id());

        using var scopeA = factory.Services.CreateScope();
        using var scopeB = factory.Services.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<NorthgateDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<NorthgateDbContext>();
        var copyA = await dbA.Policies.SingleAsync(p => p.Id == policy.Id());
        var copyB = await dbB.Policies.SingleAsync(p => p.Id == policy.Id());

        TestPolicyChanges.Touch(dbA, copyA);
        await dbA.SaveChangesAsync();
        TestPolicyChanges.Touch(dbB, copyB);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());
    }
}
