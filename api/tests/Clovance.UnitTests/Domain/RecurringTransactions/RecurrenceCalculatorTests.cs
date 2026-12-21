using Clovance.ApiService.Domain.RecurringTransactions;

namespace Clovance.UnitTests.Domain.RecurringTransactions;

public class RecurrenceCalculatorTests
{
    [Theory]
    [InlineData("2026-01-01", "2026-01-01", "2026-01-01")]
    [InlineData("2026-01-01", "2026-01-10", "2026-01-10")]
    [InlineData("2026-01-01", "2025-12-20", "2026-01-01")]
    public void Daily_FindsFirstOccurrenceOnOrAfter(
        string start,
        string notBefore,
        string expected)
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            DateOnly.Parse(start),
            RecurringFrequency.Daily,
            1,
            null,
            DateOnly.Parse(notBefore));

        Assert.Equal(DateOnly.Parse(expected), result);
    }

    [Fact]
    public void Daily_WithInterval_SkipsIntermediateDays()
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            new DateOnly(2026, 1, 1),
            RecurringFrequency.Daily,
            3,
            null,
            new DateOnly(2026, 1, 10));

        Assert.Equal(new DateOnly(2026, 1, 10), result);
    }

    [Fact]
    public void Weekly_UsesTheAnchorWeekday()
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            new DateOnly(2026, 1, 1), // Thursday
            RecurringFrequency.Weekly,
            1,
            null,
            new DateOnly(2026, 1, 10));

        Assert.Equal(new DateOnly(2026, 1, 15), result);
    }

    [Fact]
    public void Weekly_WithInterval_MovesByWeeksFromAnchor()
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            new DateOnly(2026, 1, 1),
            RecurringFrequency.Weekly,
            2,
            null,
            new DateOnly(2026, 1, 10));

        Assert.Equal(new DateOnly(2026, 1, 15), result);
    }

    [Theory]
    [InlineData("2026-01-31", "2026-01-31", "2026-01-31")]
    [InlineData("2026-01-31", "2026-02-01", "2026-02-28")]
    [InlineData("2026-01-31", "2026-03-01", "2026-03-31")]
    [InlineData("2026-01-31", "2026-04-01", "2026-04-30")]
    [InlineData("2026-01-31", "2026-05-01", "2026-05-31")]
    [InlineData("2024-01-31", "2024-02-15", "2024-02-29")]
    public void Monthly_ClampsToMonthEndAndReturnsToAnchorDay(
        string start,
        string notBefore,
        string expected)
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            DateOnly.Parse(start),
            RecurringFrequency.Monthly,
            1,
            null,
            DateOnly.Parse(notBefore));

        Assert.Equal(DateOnly.Parse(expected), result);
    }

    [Fact]
    public void Monthly_WithInterval_UsesTheAnchorMonth()
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            new DateOnly(2026, 1, 31),
            RecurringFrequency.Monthly,
            2,
            null,
            new DateOnly(2026, 2, 1));

        Assert.Equal(new DateOnly(2026, 3, 31), result);
    }

    [Theory]
    [InlineData("2024-02-29", "2024-02-29", "2024-02-29")]
    [InlineData("2024-02-29", "2025-01-01", "2025-02-28")]
    [InlineData("2024-02-29", "2025-03-01", "2026-02-28")]
    [InlineData("2024-02-29", "2028-01-01", "2028-02-29")]
    public void Yearly_ClampsLeapDayAndRestoresItInLeapYears(
        string start,
        string notBefore,
        string expected)
    {
        var result = RecurrenceCalculator.FindNextOccurrence(
            DateOnly.Parse(start),
            RecurringFrequency.Yearly,
            1,
            null,
            DateOnly.Parse(notBefore));

        Assert.Equal(DateOnly.Parse(expected), result);
    }

    [Fact]
    public void EndDate_IsInclusiveAndStopsAfterIt()
    {
        var start = new DateOnly(2026, 1, 1);
        var end = new DateOnly(2026, 1, 3);

        Assert.Equal(
            new DateOnly(2026, 1, 3),
            RecurrenceCalculator.FindNextOccurrence(
                start,
                RecurringFrequency.Daily,
                1,
                end,
                new DateOnly(2026, 1, 3)));

        Assert.Null(
            RecurrenceCalculator.FindNextOccurrence(
                start,
                RecurringFrequency.Daily,
                1,
                end,
                new DateOnly(2026, 1, 4)));
    }

    [Fact]
    public void FutureStart_ReturnsStartDate()
    {
        var start = new DateOnly(2026, 6, 10);

        var result = RecurrenceCalculator.FindNextOccurrence(
            start,
            RecurringFrequency.Monthly,
            1,
            null,
            new DateOnly(2026, 1, 1));

        Assert.Equal(start, result);
    }

    [Fact]
    public void InvalidInterval_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RecurrenceCalculator.FindNextOccurrence(
                new DateOnly(2026, 1, 1),
                RecurringFrequency.Daily,
                0,
                null,
                new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void InvalidFrequency_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RecurrenceCalculator.FindNextOccurrence(
                new DateOnly(2026, 1, 1),
                (RecurringFrequency)999,
                1,
                null,
                new DateOnly(2026, 1, 1)));
    }
}
