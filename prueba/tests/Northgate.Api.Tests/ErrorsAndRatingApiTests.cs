using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class ErrorsAndRatingApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Business_types_and_rates_are_listed()
    {
        var types = await factory.CreateClient().GetFromJsonAsync<JsonElement[]>("/api/rating/business-types");

        Assert.Equal(
            [("Office", 1.20m), ("RetailShop", 2.10m), ("Restaurant", 3.40m), ("Workshop", 4.50m)],
            types!.Select(t => (t.GetProperty("code").GetString(), t.GetProperty("ratePerThousand").GetDecimal())));
    }

    [Fact]
    public async Task Start_date_window_is_today_to_60_days_ahead_in_business_time()
    {
        var window = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/rating/start-date-window");

        // ApiFactory.Now is 2026-12-04T10:00Z, which is 2026-12-04 in Europe/Madrid.
        Assert.Equal("2026-12-04", window.GetProperty("today").GetString());
        Assert.Equal("2026-12-04", window.GetProperty("earliest").GetString());
        Assert.Equal("2027-02-02", window.GetProperty("latest").GetString());
    }

    [Fact]
    public async Task Unknown_route_uses_problem_format()
    {
        await IsProblem(await factory.CreateClient().GetAsync("/api/nothing-here"), HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Unhandled_exception_is_500_without_internals()
    {
        var client = factory.WithWebHostBuilder(b => b.Configure(app =>
        {
            app.UseExceptionHandler();
            app.Run(_ => throw new InvalidOperationException("secret connection detail"));
        })).CreateClient();

        var response = await client.GetAsync("/boom");
        var problem = await IsProblem(response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");

        var raw = problem.GetRawText();
        Assert.DoesNotContain("secret", raw);
        Assert.DoesNotContain("InvalidOperationException", raw);
        Assert.False(problem.TryGetProperty("exception", out _));
    }
}
