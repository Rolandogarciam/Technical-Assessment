using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Persistence;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class IssueExpiryApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Expired_quote_cannot_be_issued()
    {
        var client = factory.CreateClient();
        var quote = await client.CreateQuoteAsync();

        factory.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 4, 9, 0, 0, TimeSpan.Zero));
        await IsProblem(await client.PostAsJsonAsync($"/api/quotes/{quote.Id()}/issue", new { }), (HttpStatusCode)422, "QUOTE_EXPIRED");

        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<NorthgateDbContext>().Policies.AnyAsync(p => p.QuoteId == quote.Id()));
    }
}
