using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

// Own fixture per class: each test class gets an empty database, so totals are exact.
public class PolicySearchApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string[] Numbers(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("policyNumber").GetString()!).ToArray();

    private async Task<(string Cafe, string Taller, string Bakery)> SeedAsync()
    {
        async Task<JsonElement> Issue(string name, string type)
        {
            factory.Clock.Advance(TimeSpan.FromSeconds(1));
            return await _client.IssueAsync((await _client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(name: name, type: type))).Id());
        }

        var cafe = await Issue("Café Lumière", "Restaurant");
        var taller = await Issue("Taller Ruiz", "Workshop");
        var bakery = await Issue("Panadería Sol", "RetailShop");
        await _client.PostAsJsonAsync($"/api/policies/{taller.Id()}/cancellation", new { effectiveDate = "2027-01-10", reason = "Business closed" });
        return (cafe.GetProperty("policyNumber").GetString()!, taller.GetProperty("policyNumber").GetString()!, bakery.GetProperty("policyNumber").GetString()!);
    }

    [Fact]
    public async Task Search_filter_and_paginate()
    {
        var (cafe, taller, bakery) = await SeedAsync();

        var all = await _client.GetFromJsonAsync<JsonElement>("/api/policies");
        Assert.Equal([bakery, taller, cafe], Numbers(all));
        var first = all.GetProperty("items")[0];
        Assert.Equal("Panadería Sol", first.GetProperty("businessName").GetString());
        Assert.Equal("Active", first.GetProperty("status").GetString());
        Assert.Equal(600000m, first.GetProperty("insuredValue").GetDecimal());

        Assert.Equal([cafe], Numbers(await _client.GetFromJsonAsync<JsonElement>("/api/policies?search=lumi")));
        Assert.Equal([taller], Numbers(await _client.GetFromJsonAsync<JsonElement>($"/api/policies?search={taller}")));
        Assert.Empty(Numbers(await _client.GetFromJsonAsync<JsonElement>("/api/policies?search=.*")));

        var cancelled = await _client.GetFromJsonAsync<JsonElement>("/api/policies?status=cancelled");
        Assert.Equal([taller], Numbers(cancelled));
        Assert.Equal(0m, cancelled.GetProperty("items")[0].GetProperty("annualPremiumInForce").GetDecimal());
        Assert.Equal([bakery, cafe], Numbers(await _client.GetFromJsonAsync<JsonElement>("/api/policies?status=Active")));

        var page2 = await _client.GetFromJsonAsync<JsonElement>("/api/policies?page=2&pageSize=2");
        Assert.Equal([cafe], Numbers(page2));
        Assert.Equal((2, 2, 3L, 2), (page2.GetProperty("page").GetInt32(), page2.GetProperty("pageSize").GetInt32(),
            page2.GetProperty("totalCount").GetInt64(), page2.GetProperty("totalPages").GetInt32()));

        var beyond = await _client.GetFromJsonAsync<JsonElement>("/api/policies?page=9&pageSize=2");
        Assert.Empty(Numbers(beyond));
        Assert.Equal(3, beyond.GetProperty("totalCount").GetInt64());

        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 12, 10, 10, 0, 0, TimeSpan.Zero));
        Assert.Equal([bakery, cafe], Numbers(await _client.GetFromJsonAsync<JsonElement>("/api/policies?status=Expired")));
        Assert.Empty(Numbers(await _client.GetFromJsonAsync<JsonElement>("/api/policies?status=Active")));
        Assert.Equal([taller], Numbers(await _client.GetFromJsonAsync<JsonElement>("/api/policies?status=Cancelled")));
    }

    [Theory]
    [InlineData("status=Lapsed", "status", "STATUS_UNKNOWN")]
    [InlineData("page=0", "page", "PAGE_OUT_OF_RANGE")]
    [InlineData("pageSize=0", "pageSize", "PAGE_OUT_OF_RANGE")]
    [InlineData("pageSize=51", "pageSize", "PAGE_OUT_OF_RANGE")]
    public async Task Invalid_query_is_400(string query, string field, string code)
    {
        var problem = await IsProblem(await _client.GetAsync($"/api/policies?{query}"), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal([code], FieldCodes(problem, field));
    }
}
