using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Northgate.Persistence;

// Stored as yyyy-MM-dd so calendar dates never shift with time zones and still sort correctly.
public static class DateOnlyAsIsoString
{
    public static readonly ValueConverter<DateOnly, string> Converter = new(
        d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        s => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None));
}
