using System.Globalization;
using Northgate.Domain.Errors;

namespace Northgate.Domain.Rating;

public static class InsuredValueRule
{
    private static readonly CultureInfo Display = CultureInfo.GetCultureInfo("en-IE");

    public static void Check(string field, decimal? value, List<FieldError> errors)
    {
        if (value is null)
            errors.Add(new(field, "INSURED_VALUE_REQUIRED", "Insured value is required."));
        else if (value < RatingEngine.MinInsuredValue || value > RatingEngine.MaxInsuredValue)
            errors.Add(new(field, "INSURED_VALUE_OUT_OF_RANGE",
                $"Insured value must be between {RatingEngine.MinInsuredValue.ToString("N2", Display)} and {RatingEngine.MaxInsuredValue.ToString("N2", Display)}."));
        else if (!Money.HasAtMostTwoDecimals(value.Value))
            errors.Add(new(field, "INSURED_VALUE_PRECISION", "Insured value can have at most two decimals."));
    }
}
