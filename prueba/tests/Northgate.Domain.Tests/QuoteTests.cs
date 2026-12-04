using Northgate.Domain.Errors;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;

namespace Northgate.Domain.Tests;

public class QuoteTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);

    private static QuoteInput Valid(string? name = "Café Lumière", string? type = "Restaurant", decimal? value = 600_000m, string? start = "2026-12-10") =>
        QuoteInput.Validate(name, type, value, start is null ? null : DateOnly.Parse(start), Today);

    private static IReadOnlyList<FieldError> ErrorsOf(Action act) => Assert.Throws<ValidationException>(act).Errors;

    [Fact]
    public void Valid_input_creates_priced_quote()
    {
        var quote = Quote.Create("id", "Q-2026-000001", Valid(), Today, new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc), "maria.lopez");

        Assert.Equal(2244.00m, quote.AnnualPremium);
        Assert.Equal(new DateOnly(2027, 12, 9), quote.EndDate);
        Assert.Equal(new DateOnly(2027, 1, 3), quote.ValidUntil);
        Assert.Equal(BusinessType.Restaurant, quote.BusinessType);
    }

    [Fact]
    public void Quote_is_valid_through_validUntil_and_expired_after()
    {
        var quote = Quote.Create("id", "Q", Valid(), Today, DateTime.UtcNow, "maria.lopez");

        Assert.Equal(QuoteStatus.Valid, quote.StatusOn(new DateOnly(2027, 1, 3)));
        Assert.Equal(QuoteStatus.Expired, quote.StatusOn(new DateOnly(2027, 1, 4)));
    }

    [Fact]
    public void Business_name_is_trimmed() => Assert.Equal("Acme", Valid(name: "  Acme  ").BusinessName);

    [Theory]
    [InlineData(null, "BUSINESS_NAME_REQUIRED")]
    [InlineData("   ", "BUSINESS_NAME_REQUIRED")]
    [InlineData("A", "BUSINESS_NAME_LENGTH")]
    public void Invalid_business_name(string? name, string code) =>
        Assert.Equal(code, Assert.Single(ErrorsOf(() => Valid(name: name))).Code);

    [Fact]
    public void Business_name_longer_than_120_is_rejected() =>
        Assert.Equal("BUSINESS_NAME_LENGTH", Assert.Single(ErrorsOf(() => Valid(name: new string('a', 121)))).Code);

    [Fact]
    public void Business_name_of_120_is_accepted() => Valid(name: new string('a', 120));

    [Theory]
    [InlineData(null, "BUSINESS_TYPE_REQUIRED")]
    [InlineData("Hotel", "BUSINESS_TYPE_UNKNOWN")]
    public void Invalid_business_type(string? type, string code)
    {
        var error = Assert.Single(ErrorsOf(() => Valid(type: type)));
        Assert.Equal(("businessType", code), (error.Field, error.Code));
    }

    [Theory]
    [InlineData("10000")]
    [InlineData("2000000")]
    public void Insured_value_boundaries_accepted(string value) => Valid(value: decimal.Parse(value));

    [Theory]
    [InlineData("9999.99", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("2000000.01", "INSURED_VALUE_OUT_OF_RANGE")]
    [InlineData("50000.123", "INSURED_VALUE_PRECISION")]
    public void Invalid_insured_value(string value, string code)
    {
        var error = Assert.Single(ErrorsOf(() => Valid(value: decimal.Parse(value))));
        Assert.Equal(("insuredValue", code), (error.Field, error.Code));
    }

    [Fact]
    public void Missing_insured_value() =>
        Assert.Equal("INSURED_VALUE_REQUIRED", Assert.Single(ErrorsOf(() => Valid(value: null))).Code);

    [Theory]
    [InlineData("2026-12-04")]
    [InlineData("2027-02-02")]
    public void Start_date_window_boundaries_accepted(string start) => Valid(start: start);

    [Theory]
    [InlineData("2026-12-03")]
    [InlineData("2027-02-03")]
    public void Start_date_outside_window(string start)
    {
        var error = Assert.Single(ErrorsOf(() => Valid(start: start)));
        Assert.Equal(("startDate", "START_DATE_OUT_OF_WINDOW"), (error.Field, error.Code));
    }

    [Fact]
    public void Every_invalid_field_is_reported()
    {
        var errors = ErrorsOf(() => Valid(name: "", type: "Hotel", value: 5_000m, start: "2026-12-01"));

        Assert.Equal(["businessName", "businessType", "insuredValue", "startDate"], errors.Select(e => e.Field));
    }
}
