using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using static Northgate.Api.Tests.ProblemAssert;

namespace Northgate.Api.Tests;

public class QuotesApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static object Body(string? name = "Café Lumière", string? type = "Restaurant", decimal? value = 600_000m, string? start = "2026-12-10") =>
        new { businessName = name, businessType = type, insuredValue = value, startDate = start };

    private async Task<JsonElement> CreateOk(object body)
    {
        var response = await _client.PostAsJsonAsync("/api/quotes", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Creates_priced_quote()
    {
        var response = await _client.PostAsJsonAsync("/api/quotes", Body());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var quote = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2244.00m, quote.GetProperty("annualPremium").GetDecimal());
        Assert.Equal("2027-12-09", quote.GetProperty("endDate").GetString());
        Assert.Equal("2027-01-03", quote.GetProperty("validUntil").GetString());
        Assert.Equal("Valid", quote.GetProperty("status").GetString());
        Assert.Equal("Restaurant", quote.GetProperty("businessType").GetString());
        Assert.Matches(@"^Q-2026-\d{6}$", quote.GetProperty("quoteNumber").GetString());
        Assert.True(quote.GetProperty("rating").GetProperty("largeValueLoadingApplied").GetBoolean());
        Assert.Equal($"/api/quotes/{quote.GetProperty("id").GetString()}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Quote_numbers_are_consecutive()
    {
        var first = (await CreateOk(Body())).GetProperty("quoteNumber").GetString()!;
        var second = (await CreateOk(Body())).GetProperty("quoteNumber").GetString()!;

        Assert.Equal(int.Parse(first[^6..]) + 1, int.Parse(second[^6..]));
    }

    [Fact]
    public async Task Created_quote_can_be_read_back()
    {
        var created = await CreateOk(Body());

        var read = await _client.GetFromJsonAsync<JsonElement>($"/api/quotes/{created.GetProperty("id").GetString()}");

        Assert.Equal(created.GetProperty("quoteNumber").GetString(), read.GetProperty("quoteNumber").GetString());
        Assert.Equal(2244.00m, read.GetProperty("annualPremium").GetDecimal());
        Assert.Equal(600000m, read.GetProperty("insuredValue").GetDecimal());
        Assert.Equal("2026-12-10", read.GetProperty("startDate").GetString());
    }

    [Theory]
    [InlineData("6750a1c2e4b0a1b2c3d4e5f6")]
    [InlineData("not-an-id")]
    public async Task Unknown_quote_is_404(string id)
    {
        var problem = await IsProblem(await _client.GetAsync($"/api/quotes/{id}"), HttpStatusCode.NotFound, "QUOTE_NOT_FOUND");
        Assert.Equal(0, problem.GetProperty("errors").GetArrayLength());
    }

    [Theory]
    [InlineData("10000.00")]
    [InlineData("2000000.00")]
    public async Task Insured_value_boundaries_are_accepted(string value) => await CreateOk(Body(value: Dec(value)));

    [Theory]
    [InlineData("9999.99", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("2000000.01", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("50000.123", "INSURED_VALUE_PRECISION")]
    public async Task Invalid_insured_value_is_400(string value, string code)
    {
        var problem = await IsProblem(await _client.PostAsJsonAsync("/api/quotes", Body(value: Dec(value))), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal([code], FieldCodes(problem, "insuredValue"));
    }

    // Exact boundary amounts: a double literal cast to decimal is not exact (.NET 11 keeps the full binary value).
    private static decimal Dec(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2026-12-04")]
    [InlineData("2027-02-02")]
    public async Task Start_date_window_boundaries_are_accepted(string start) => await CreateOk(Body(start: start));

    [Theory]
    [InlineData("2026-12-03")]
    [InlineData("2027-02-03")]
    public async Task Start_date_outside_window_is_400(string start)
    {
        var problem = await IsProblem(await _client.PostAsJsonAsync("/api/quotes", Body(start: start)), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["START_DATE_OUT_OF_WINDOW"], FieldCodes(problem, "startDate"));
    }

    [Theory]
    [InlineData("", "BUSINESS_NAME_REQUIRED")]
    [InlineData("A", "BUSINESS_NAME_LENGTH")]
    public async Task Invalid_business_name_is_400(string name, string code)
    {
        var problem = await IsProblem(await _client.PostAsJsonAsync("/api/quotes", Body(name: name)), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal([code], FieldCodes(problem, "businessName"));
    }

    [Fact]
    public async Task Unknown_business_type_is_400()
    {
        var problem = await IsProblem(await _client.PostAsJsonAsync("/api/quotes", Body(type: "Hotel")), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["BUSINESS_TYPE_UNKNOWN"], FieldCodes(problem, "businessType"));
    }

    [Fact]
    public async Task Every_invalid_field_is_reported()
    {
        var problem = await IsProblem(
            await _client.PostAsJsonAsync("/api/quotes", Body(name: null, type: null, value: 5_000m, start: "2026-11-01")),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");

        var fields = problem.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("field").GetString());
        Assert.Equal(["businessName", "businessType", "insuredValue", "startDate"], fields);
        Assert.All(problem.GetProperty("errors").EnumerateArray(), e => Assert.False(string.IsNullOrEmpty(e.GetProperty("message").GetString())));
    }

    [Fact]
    public async Task Malformed_json_is_400()
    {
        var response = await _client.PostAsync("/api/quotes", new StringContent("{ not json", Encoding.UTF8, "application/json"));
        await IsProblem(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
    }

    [Theory]
    [InlineData("""{ "businessName": "Acme", "businessType": "Office", "insuredValue": "lots", "startDate": "2026-12-10" }""", "insuredValue")]
    [InlineData("""{ "businessName": "Acme", "businessType": "Office", "insuredValue": 50000, "startDate": "10/12/2026" }""", "startDate")]
    public async Task Wrong_json_type_is_400_on_that_field(string json, string field)
    {
        var response = await _client.PostAsync("/api/quotes", new StringContent(json, Encoding.UTF8, "application/json"));
        var problem = await IsProblem(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal(["INVALID_FORMAT"], FieldCodes(problem, field));
    }
}
