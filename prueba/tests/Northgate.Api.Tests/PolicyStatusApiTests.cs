using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests;

public class PolicyStatusApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Policy_is_active_through_end_date_and_expired_after()
    {
        var client = factory.CreateClient();
        var policy = await client.IssueAsync((await client.CreateQuoteAsync()).Id());

        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 12, 9, 12, 0, 0, TimeSpan.Zero));
        var lastDay = await client.GetFromJsonAsync<JsonElement>($"/api/policies/{policy.Id()}");
        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 12, 10, 12, 0, 0, TimeSpan.Zero));
        var after = await client.GetFromJsonAsync<JsonElement>($"/api/policies/{policy.Id()}");

        Assert.Equal("Active", lastDay.GetProperty("status").GetString());
        Assert.Equal("Expired", after.GetProperty("status").GetString());
    }
}
