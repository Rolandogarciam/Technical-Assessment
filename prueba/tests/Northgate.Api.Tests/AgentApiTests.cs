using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class AgentApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Write_without_agent_is_400()
    {
        var client = factory.CreateClient().WithoutAgent();
        var problem = await IsProblem(await client.PostAsJsonAsync("/api/quotes", ApiTestExtensions.QuoteBody()), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["AGENT_REQUIRED"], FieldCodes(problem, "X-Agent-Id"));
    }

    [Fact]
    public async Task Agent_too_short_is_400()
    {
        var client = factory.CreateClient().WithoutAgent();
        client.DefaultRequestHeaders.Add("X-Agent-Id", "x");
        var problem = await IsProblem(await client.PostAsJsonAsync("/api/quotes", ApiTestExtensions.QuoteBody()), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["AGENT_LENGTH"], FieldCodes(problem, "X-Agent-Id"));
    }

    [Fact]
    public async Task Creator_is_recorded_and_reads_need_no_agent()
    {
        var quote = await factory.CreateClient().CreateQuoteAsync();

        var read = await factory.CreateClient().WithoutAgent().GetFromJsonAsync<JsonElement>($"/api/quotes/{quote.Id()}");

        Assert.Equal(ApiFactory.Agent, read.GetProperty("createdBy").GetString());
    }
}
