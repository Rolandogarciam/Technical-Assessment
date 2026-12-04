using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests;

// Own fixture: this test advances the shared fake clock, which cannot move backwards.
public class QuoteExpiryApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Quote_is_valid_through_validUntil_and_expired_the_day_after()
    {
        var client = factory.CreateClient();
        var created = await client.PostAsJsonAsync("/api/quotes",
            new { businessName = "Acme", businessType = "Office", insuredValue = 200000m, startDate = "2026-12-10" });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 3, 22, 59, 0, TimeSpan.Zero)); // 23:59 in Madrid, still 2027-01-03
        var lastDay = await client.GetFromJsonAsync<JsonElement>($"/api/quotes/{id}");
        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 3, 23, 0, 0, TimeSpan.Zero)); // 00:00 on 2027-01-04 in Madrid
        var dayAfter = await client.GetFromJsonAsync<JsonElement>($"/api/quotes/{id}");

        Assert.Equal("2027-01-03", lastDay.GetProperty("validUntil").GetString());
        Assert.Equal("Valid", lastDay.GetProperty("status").GetString());
        Assert.Equal("Expired", dayAfter.GetProperty("status").GetString());
    }
}
