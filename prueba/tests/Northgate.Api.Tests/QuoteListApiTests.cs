using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class QuoteListApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string[] Numbers(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(q => q.GetProperty("quoteNumber").GetString()!).ToArray();

    [Fact]
    public async Task Lists_newest_first_with_filters_and_paging()
    {
        var a = await _client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(name: "Alpha Bakery"));
        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        var b = await _client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(name: "Beta Garage", type: "Workshop"));
        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        var c = await _client.CreateQuoteAsync(ApiTestExtensions.QuoteBody(name: "Gamma Office", type: "Office"));
        await _client.IssueAsync(b.Id());
        string Num(JsonElement q) => q.GetProperty("quoteNumber").GetString()!;

        var all = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?pageSize=50");
        Assert.Equal([Num(c), Num(b), Num(a)], Numbers(all).Where(n => n == Num(a) || n == Num(b) || n == Num(c)));

        var issued = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?status=issued");
        Assert.All(issued.GetProperty("items").EnumerateArray(), q => Assert.Equal("Issued", q.GetProperty("status").GetString()));
        Assert.Contains(Num(b), Numbers(issued));

        var valid = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?status=Valid&pageSize=50");
        Assert.DoesNotContain(Num(b), Numbers(valid));
        Assert.Contains(Num(a), Numbers(valid));

        var byName = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?search=gArAgE");
        Assert.Equal([Num(b)], Numbers(byName));
        var byNumber = await _client.GetFromJsonAsync<JsonElement>($"/api/quotes?search={Num(c)}");
        Assert.Equal([Num(c)], Numbers(byNumber));
        var regexChars = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?search=.*");
        Assert.Empty(Numbers(regexChars));

        var page = await _client.GetFromJsonAsync<JsonElement>("/api/quotes?page=2&pageSize=1");
        Assert.Equal(2, page.GetProperty("page").GetInt32());
        Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.True(page.GetProperty("totalCount").GetInt64() >= 3);
        Assert.Equal(page.GetProperty("totalCount").GetInt64(), page.GetProperty("totalPages").GetInt32());
    }

    [Theory]
    [InlineData("status=Foo", "status")]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=51", "pageSize")]
    public async Task Invalid_filters_are_400(string query, string field)
    {
        var problem = await IsProblem(await _client.GetAsync($"/api/quotes?{query}"), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.NotEmpty(FieldCodes(problem, field));
    }
}
