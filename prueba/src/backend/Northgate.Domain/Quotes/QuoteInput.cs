using Northgate.Domain.Errors;
using Northgate.Domain.Rating;

namespace Northgate.Domain.Quotes;

public sealed record QuoteInput(string BusinessName, BusinessType BusinessType, decimal InsuredValue, DateOnly StartDate)
{
    public const int BusinessNameMinLength = 2;
    public const int BusinessNameMaxLength = 120;
    public const int MaxStartDaysAhead = 60;

    /// <summary>The start dates a new quote accepts: today to today + 60 days (inclusive), in business-calendar days.</summary>
    public static (DateOnly Earliest, DateOnly Latest) StartWindow(DateOnly today) => (today, today.AddDays(MaxStartDaysAhead));

    public static QuoteInput Validate(string? businessName, string? businessType, decimal? insuredValue, DateOnly? startDate, DateOnly today)
    {
        var errors = new List<FieldError>();

        var name = businessName?.Trim();
        if (string.IsNullOrEmpty(name))
            errors.Add(new("businessName", "BUSINESS_NAME_REQUIRED", "Business name is required."));
        else if (name.Length is < BusinessNameMinLength or > BusinessNameMaxLength)
            errors.Add(new("businessName", "BUSINESS_NAME_LENGTH", $"Business name must be between {BusinessNameMinLength} and {BusinessNameMaxLength} characters."));

        BusinessType type = default;
        if (string.IsNullOrWhiteSpace(businessType))
            errors.Add(new("businessType", "BUSINESS_TYPE_REQUIRED", "Business type is required."));
        else if (!BusinessTypes.TryParse(businessType, out type))
            errors.Add(new("businessType", "BUSINESS_TYPE_UNKNOWN", $"Business type must be one of: {string.Join(", ", BusinessTypes.All.Select(t => t.Code))}."));

        InsuredValueRule.Check("insuredValue", insuredValue, errors);

        var (earliestStart, latestStart) = StartWindow(today);
        if (startDate is null)
            errors.Add(new("startDate", "START_DATE_REQUIRED", "Start date is required."));
        else if (startDate < earliestStart || startDate > latestStart)
            errors.Add(new("startDate", "START_DATE_OUT_OF_WINDOW", $"Start date must be between {earliestStart:yyyy-MM-dd} and {latestStart:yyyy-MM-dd}."));

        if (errors.Count > 0)
            throw new ValidationException(errors);

        return new QuoteInput(name!, type, insuredValue!.Value, startDate!.Value);
    }
}
