using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests;

public class PolicyHistoryApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task History_lists_versions_and_movements_in_order_with_running_total()
    {
        var client = factory.CreateClient();
        var id = (await client.IssueAsync((await client.CreateQuoteAsync()).Id())).Id();

        var endorsed = await (await client.PostAsJsonAsync($"/api/policies/{id}/endorsements",
            new { newInsuredValue = 800000m, effectiveDate = "2027-06-10", reason = "New kitchen" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2992.00m, endorsed.GetProperty("annualPremiumInForce").GetDecimal());
        await client.PostAsJsonAsync($"/api/policies/{id}/cancellation", new { effectiveDate = "2027-09-01", reason = "Business closed" });

        var policy = await client.GetFromJsonAsync<JsonElement>($"/api/policies/{id}");

        var versions = policy.GetProperty("versions").EnumerateArray().ToList();
        Assert.Equal([(1, "Issue"), (2, "Endorsement"), (3, "Cancellation")],
            versions.Select(v => (v.GetProperty("versionNumber").GetInt32(), v.GetProperty("type").GetString())));
        Assert.Equal(0m, versions[2].GetProperty("annualPremium").GetDecimal());

        var movements = policy.GetProperty("movements").EnumerateArray().ToList();
        Assert.Equal([1, 2, 3], movements.Select(m => m.GetProperty("sequence").GetInt32()));
        Assert.Equal([2244.00m, 375.02m, -819.73m], movements.Select(m => m.GetProperty("amount").GetDecimal()));
        Assert.Equal([2244.00m, 2619.02m, 1799.29m], movements.Select(m => m.GetProperty("runningNetPremium").GetDecimal()));
        Assert.Equal(1799.29m, policy.GetProperty("netPremium").GetDecimal());
        Assert.Equal(0m, policy.GetProperty("annualPremiumInForce").GetDecimal());
        Assert.All(movements, m =>
        {
            foreach (var field in new[] { "type", "effectiveDate", "daysRemaining", "totalTermDays", "annualPremiumBefore", "annualPremiumAfter", "performedBy", "performedAt", "reason" })
                Assert.True(m.TryGetProperty(field, out _), field);
        });
    }
}
