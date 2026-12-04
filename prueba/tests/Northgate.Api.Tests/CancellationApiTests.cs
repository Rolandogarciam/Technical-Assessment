using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class CancellationApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> NewPolicyAsync() => (await _client.IssueAsync((await _client.CreateQuoteAsync()).Id())).Id();

    private Task<HttpResponseMessage> Cancel(string id, object body) => _client.PostAsJsonAsync($"/api/policies/{id}/cancellation", body);

    [Fact]
    public async Task Cancellation_refunds_and_closes_the_policy()
    {
        var id = await NewPolicyAsync();
        var before = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{id}");
        Assert.Equal(JsonValueKind.Null, before.GetProperty("cancellation").ValueKind);

        var response = await Cancel(id, new { effectiveDate = "2027-06-10", reason = "Business closed" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Cancelled", policy.GetProperty("status").GetString());
        Assert.Equal(0m, policy.GetProperty("annualPremiumInForce").GetDecimal());
        Assert.Equal(1118.93m, policy.GetProperty("netPremium").GetDecimal());
        var cancellation = policy.GetProperty("cancellation");
        Assert.Equal("2027-06-10", cancellation.GetProperty("effectiveDate").GetString());
        Assert.Equal(-1125.07m, cancellation.GetProperty("refund").GetDecimal());
        Assert.Equal(ApiFactory.Agent, cancellation.GetProperty("cancelledBy").GetString());
        Assert.Equal("Business closed", cancellation.GetProperty("reason").GetString());
        Assert.Equal("Cancellation", policy.GetProperty("movements")[1].GetProperty("type").GetString());
        Assert.Equal(before.GetProperty("movements")[0].GetRawText(), policy.GetProperty("movements")[0].GetRawText());

        var reread = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{id}");
        Assert.Equal(policy.GetRawText(), reread.GetRawText());
    }

    [Fact]
    public async Task Cancel_twice_and_endorse_after_cancel_are_409()
    {
        var id = await NewPolicyAsync();
        Assert.Equal(HttpStatusCode.Created, (await Cancel(id, new { effectiveDate = "2027-06-10", reason = "Business closed" })).StatusCode);

        await IsProblem(await Cancel(id, new { effectiveDate = "2027-07-10", reason = "Again" }), HttpStatusCode.Conflict, "POLICY_CANCELLED");
        await IsProblem(await _client.PostAsJsonAsync($"/api/policies/{id}/endorsements",
            new { newInsuredValue = 800000m, effectiveDate = "2027-07-10", reason = "More" }), HttpStatusCode.Conflict, "POLICY_CANCELLED");

        var policy = await _client.GetFromJsonAsync<JsonElement>($"/api/policies/{id}");
        Assert.Equal(2, policy.GetProperty("movements").GetArrayLength());
    }

    [Fact]
    public async Task Field_errors_are_400()
    {
        var id = await NewPolicyAsync();
        var problem = await IsProblem(await Cancel(id, new { effectiveDate = "2027-12-10" }), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["EFFECTIVE_DATE_OUTSIDE_TERM"], FieldCodes(problem, "effectiveDate"));
        Assert.Equal(["REASON_REQUIRED"], FieldCodes(problem, "reason"));
    }

    [Fact]
    public async Task Unknown_policy_is_404() =>
        await IsProblem(await Cancel("6750a1c2e4b0a1b2c3d4e5f6", new { effectiveDate = "2027-01-10", reason = "Closed" }), HttpStatusCode.NotFound, "POLICY_NOT_FOUND");
}
