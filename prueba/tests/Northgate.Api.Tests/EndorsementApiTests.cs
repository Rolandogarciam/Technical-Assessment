using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class EndorsementApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> NewPolicyAsync() => (await _client.IssueAsync((await _client.CreateQuoteAsync()).Id())).Id();

    private Task<HttpResponseMessage> Endorse(string id, object body) => _client.PostAsJsonAsync($"/api/policies/{id}/endorsements", body);

    [Fact]
    public async Task Endorsement_reprices_and_records_movement()
    {
        var id = await NewPolicyAsync();

        var response = await Endorse(id, new { newInsuredValue = 800000.00m, effectiveDate = "2027-06-10", reason = "New kitchen equipment" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/policies/{id}", response.Headers.Location?.AbsolutePath);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2992.00m, policy.GetProperty("annualPremiumInForce").GetDecimal());
        Assert.Equal(800000.00m, policy.GetProperty("insuredValue").GetDecimal());
        Assert.Equal(2619.02m, policy.GetProperty("netPremium").GetDecimal());

        var movement = policy.GetProperty("movements")[1];
        Assert.Equal("Endorsement", movement.GetProperty("type").GetString());
        Assert.Equal(375.02m, movement.GetProperty("amount").GetDecimal());
        Assert.Equal(183, movement.GetProperty("daysRemaining").GetInt32());
        Assert.Equal("New kitchen equipment", movement.GetProperty("reason").GetString());
        Assert.Equal(ApiFactory.Agent, movement.GetProperty("performedBy").GetString());
        Assert.Equal("Endorsement", policy.GetProperty("versions")[1].GetProperty("type").GetString());

        var reread = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{id}");
        Assert.Equal(policy.GetRawText(), reread.GetRawText());
    }

    [Fact]
    public async Task Return_premium_is_negative()
    {
        var id = await NewPolicyAsync();
        var policy = await (await Endorse(id, new { newInsuredValue = 400000m, effectiveDate = "2027-06-10", reason = "Sold equipment" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(-443.21m, policy.GetProperty("movements")[1].GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task Field_errors_are_400()
    {
        var id = await NewPolicyAsync();
        var problem = await IsProblem(await Endorse(id, new { newInsuredValue = 2500000m, effectiveDate = "2026-12-03", reason = "x" }),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");

        Assert.Equal(["INSURED_VALUE_OUT_OF_RANGE"], FieldCodes(problem, "newInsuredValue"));
        Assert.Equal(["EFFECTIVE_DATE_IN_PAST"], FieldCodes(problem, "effectiveDate"));
        Assert.Equal(["REASON_LENGTH"], FieldCodes(problem, "reason"));
    }

    [Fact]
    public async Task Effective_date_outside_term_is_400()
    {
        var id = await NewPolicyAsync();
        var problem = await IsProblem(await Endorse(id, new { newInsuredValue = 800000m, effectiveDate = "2027-12-10", reason = "Late change" }),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["EFFECTIVE_DATE_OUTSIDE_TERM"], FieldCodes(problem, "effectiveDate"));
    }

    [Fact]
    public async Task Same_value_is_422()
    {
        var id = await NewPolicyAsync();
        await IsProblem(await Endorse(id, new { newInsuredValue = 600000m, effectiveDate = "2027-01-10", reason = "No change" }),
            (HttpStatusCode)422, "ENDORSEMENT_NO_CHANGE");
    }

    [Fact]
    public async Task Unknown_policy_is_404() =>
        await IsProblem(await Endorse("6750a1c2e4b0a1b2c3d4e5f6", new { newInsuredValue = 800000m, effectiveDate = "2027-01-10", reason = "Change" }),
            HttpStatusCode.NotFound, "POLICY_NOT_FOUND");

    [Fact]
    public async Task Missing_agent_is_400()
    {
        var id = await NewPolicyAsync();
        var problem = await IsProblem(await factory.CreateClient().WithoutAgent().PostAsJsonAsync($"/api/policies/{id}/endorsements",
            new { newInsuredValue = 800000m, effectiveDate = "2027-01-10", reason = "Change" }), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["AGENT_REQUIRED"], FieldCodes(problem, "X-Agent-Id"));
    }

    [Fact]
    public async Task Concurrent_endorsements_never_lose_a_movement()
    {
        var id = await NewPolicyAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 6).Select(i =>
            factory.CreateClient().PostAsJsonAsync($"/api/policies/{id}/endorsements",
                new { newInsuredValue = 600000m + i * 10000m, effectiveDate = "2027-01-10", reason = $"Change {i}" })));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        foreach (var conflict in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
            await IsProblem(conflict, HttpStatusCode.Conflict, "CONCURRENT_MODIFICATION");

        var policy = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{id}");
        Assert.Equal(1 + responses.Count(r => r.StatusCode == HttpStatusCode.Created), policy.GetProperty("movements").GetArrayLength());
        Assert.Equal(Enumerable.Range(1, policy.GetProperty("movements").GetArrayLength()),
            policy.GetProperty("movements").EnumerateArray().Select(m => m.GetProperty("sequence").GetInt32()));
    }
}

public class EndorseExpiredApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Expired_policy_is_409()
    {
        var client = factory.CreateClient();
        var id = (await client.IssueAsync((await client.CreateQuoteAsync()).Id())).Id();

        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 12, 10, 10, 0, 0, TimeSpan.Zero));
        await IsProblem(await client.PostAsJsonAsync($"/api/policies/{id}/endorsements",
            new { newInsuredValue = 800000m, effectiveDate = "2027-12-10", reason = "Too late" }), HttpStatusCode.Conflict, "POLICY_EXPIRED");
    }
}
