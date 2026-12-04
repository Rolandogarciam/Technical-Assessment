namespace Northgate.Domain.Rating;

public static class ProRata
{
    // Days from the effective date to the term end, both inclusive.
    public static int DaysRemaining(DateOnly effectiveDate, DateOnly endDate) => endDate.DayNumber - effectiveDate.DayNumber + 1;

    public static decimal Amount(decimal annualAmount, int daysRemaining, int totalTermDays) =>
        Money.Round(annualAmount * daysRemaining / totalTermDays);
}
