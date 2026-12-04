using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests;

public static class ApiTestExtensions
{
    public static object QuoteBody(string name = "Café Lumière", string type = "Restaurant", decimal value = 600_000m, string start = "2026-12-10") =>
        new { businessName = name, businessType = type, insuredValue = value, startDate = start };

    public static async Task<JsonElement> CreateQuoteAsync(this HttpClient client, object? body = null)
    {
        var response = await client.PostAsJsonAsync("/api/quotes", body ?? QuoteBody());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static async Task<JsonElement> IssueAsync(this HttpClient client, string quoteId, object? body = null)
    {
        var response = await client.PostAsJsonAsync($"/api/quotes/{quoteId}/issue", body ?? new { });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static string Id(this JsonElement element) => element.GetProperty("id").GetString()!;

    public static HttpClient WithoutAgent(this HttpClient client)
    {
        client.DefaultRequestHeaders.Remove("X-Agent-Id");
        return client;
    }
}
