namespace Clovance.ApiService.Domain.RecurringTransactions;

public static class RecurrenceCalculator
{
    /// <summary>
    /// Returns the first occurrence on or after <paramref name="notBefore"/>, never chaining from a
    /// previously clamped date. Monthly and yearly schedules keep the original anchor day and clamp
    /// only in months/years that do not have it (day 31, Feb 29).
    /// </summary>
    public static DateOnly? FindNextOccurrence(
        DateOnly startDate,
        RecurringFrequency frequency,
        int interval,
        DateOnly? endDate,
        DateOnly notBefore)
    {
        if (interval < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), "Interval must be at least 1.");
        }

        if (!Enum.IsDefined(frequency))
        {
            throw new ArgumentOutOfRangeException(nameof(frequency), "Recurring frequency is invalid.");
        }

        if (endDate.HasValue && endDate.Value < startDate)
        {
            return null;
        }

        var candidate = notBefore <= startDate
            ? startDate
            : CalculateOnOrAfter(startDate, frequency, interval, notBefore);

        return endDate.HasValue && candidate > endDate.Value ? null : candidate;
    }

    private static DateOnly CalculateOnOrAfter(
        DateOnly startDate,
        RecurringFrequency frequency,
        int interval,
        DateOnly notBefore)
    {
        return frequency switch
        {
            RecurringFrequency.Daily => AddSteps(startDate, interval, notBefore),
            RecurringFrequency.Weekly => AddSteps(startDate, checked(interval * 7), notBefore),
            RecurringFrequency.Monthly => MonthlyOnOrAfter(startDate, interval, notBefore),
            RecurringFrequency.Yearly => YearlyOnOrAfter(startDate, interval, notBefore),
            _ => throw new ArgumentOutOfRangeException(nameof(frequency), "Recurring frequency is invalid.")
        };
    }

    private static DateOnly AddSteps(DateOnly startDate, int stepDays, DateOnly notBefore)
    {
        var elapsedDays = notBefore.DayNumber - startDate.DayNumber;
        var steps = (elapsedDays + stepDays - 1) / stepDays;

        return startDate.AddDays(checked(steps * stepDays));
    }

    private static DateOnly MonthlyOnOrAfter(DateOnly startDate, int interval, DateOnly notBefore)
    {
        var startMonthIndex = (long)startDate.Year * 12 + startDate.Month - 1;
        var targetMonthIndex = (long)notBefore.Year * 12 + notBefore.Month - 1;
        var monthDifference = Math.Max(0, targetMonthIndex - startMonthIndex);
        var steps = monthDifference / interval;

        var candidate = MonthlyOccurrence(startDate, steps * interval);

        if (candidate < notBefore)
        {
            candidate = MonthlyOccurrence(startDate, (steps + 1) * interval);
        }

        return candidate;
    }

    private static DateOnly MonthlyOccurrence(DateOnly startDate, long monthsToAdd)
    {
        var totalMonths = (long)startDate.Year * 12 + startDate.Month - 1 + monthsToAdd;
        var year = checked((int)(totalMonths / 12));
        var month = (int)(totalMonths % 12) + 1;
        var day = Math.Min(startDate.Day, DateTime.DaysInMonth(year, month));

        return new DateOnly(year, month, day);
    }

    private static DateOnly YearlyOnOrAfter(DateOnly startDate, int interval, DateOnly notBefore)
    {
        var yearDifference = Math.Max(0, notBefore.Year - startDate.Year);
        var steps = yearDifference / interval;

        var candidate = YearlyOccurrence(startDate, steps * interval);

        if (candidate < notBefore)
        {
            candidate = YearlyOccurrence(startDate, (steps + 1) * interval);
        }

        return candidate;
    }

    private static DateOnly YearlyOccurrence(DateOnly startDate, long yearsToAdd)
    {
        var year = checked((int)(startDate.Year + yearsToAdd));
        var day = Math.Min(startDate.Day, DateTime.DaysInMonth(year, startDate.Month));

        return new DateOnly(year, startDate.Month, day);
    }
}
