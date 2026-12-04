using Microsoft.Extensions.Time.Testing;
using Northgate.Domain.Time;

namespace Northgate.Domain.Tests;

public class BusinessCalendarTests
{
    [Theory]
    // Madrid is UTC+1 in winter and UTC+2 in summer.
    [InlineData("2026-12-04T22:59:59Z", "2026-12-04")]
    [InlineData("2026-12-04T23:00:00Z", "2026-12-05")]
    [InlineData("2026-07-01T21:59:59Z", "2026-07-01")]
    [InlineData("2026-07-01T22:00:00Z", "2026-07-02")]
    public void Today_is_the_date_in_Madrid(string utc, string expected)
    {
        var calendar = new BusinessCalendar(new FakeTimeProvider(DateTimeOffset.Parse(utc)));

        Assert.Equal(DateOnly.Parse(expected), calendar.Today);
    }
}
