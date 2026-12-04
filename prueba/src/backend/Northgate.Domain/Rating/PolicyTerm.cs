namespace Northgate.Domain.Rating;

public static class PolicyTerm
{
    // AddYears maps 29 Feb to 28 Feb, so a leap-day start ends on 27 Feb; the term must end the day before 1 Mar instead.
    public static DateOnly EndDate(DateOnly startDate)
    {
        var nextYear = startDate.Month == 2 && startDate.Day == 29
            ? new DateOnly(startDate.Year + 1, 3, 1)
            : startDate.AddYears(1);
        return nextYear.AddDays(-1);
    }
}
