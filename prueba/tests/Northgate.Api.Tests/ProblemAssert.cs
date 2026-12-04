using System.Net;
using System.Text.Json;

namespace Northgate.Api.Tests;

public static class ProblemAssert
{
    public static async Task<JsonElement> IsProblem(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal((int)status, body.GetProperty("status").GetInt32());
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
        Assert.StartsWith("https://", body.GetProperty("type").GetString());
        Assert.Equal(JsonValueKind.Array, body.GetProperty("errors").ValueKind);
        return body;
    }

    public static string[] FieldCodes(JsonElement problem, string field) =>
        problem.GetProperty("errors").EnumerateArray()
            .Where(e => e.GetProperty("field").GetString() == field)
            .Select(e => e.GetProperty("code").GetString()!)
            .ToArray();
}
