using FinTrack.Application.Recurring;
using FinTrack.Domain.Enums;

namespace FinTrack.Application.Tests.Recurring;

public class RecurringDateCalculatorTests
{
    [Fact]
    public void GetOccurrences_WhenWeeklyAnchorIsBeforeStart_NeverReturnsDateBeforeStart()
    {
        // The day-5 anchor is 15 days before the start, so a single 7-day step still lands too early.
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Weekly,
            new DateOnly(2026, 1, 20),
            endDate: null,
            dayOfMonth: 5,
            throughDate: new DateOnly(2026, 2, 15));

        Assert.NotEmpty(occurrences);
        Assert.All(occurrences, date => Assert.True(date >= new DateOnly(2026, 1, 20)));
        Assert.Equal(new DateOnly(2026, 1, 26), occurrences[0]);
    }

    [Fact]
    public void GetOccurrences_WhenWeekly_StepsEverySevenDaysThroughFinalDate()
    {
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Weekly,
            new DateOnly(2026, 3, 2),
            endDate: null,
            dayOfMonth: 2,
            throughDate: new DateOnly(2026, 3, 31));

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 3, 2),
                new DateOnly(2026, 3, 9),
                new DateOnly(2026, 3, 16),
                new DateOnly(2026, 3, 23),
                new DateOnly(2026, 3, 30)
            },
            occurrences);
    }

    [Fact]
    public void GetOccurrences_WhenMonthlyDayDoesNotExist_ClampsToLastDayOfMonth()
    {
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Monthly,
            new DateOnly(2026, 1, 31),
            endDate: null,
            dayOfMonth: 31,
            throughDate: new DateOnly(2026, 4, 30));

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 1, 31),
                new DateOnly(2026, 2, 28),
                new DateOnly(2026, 3, 31),
                new DateOnly(2026, 4, 30)
            },
            occurrences);
    }

    [Fact]
    public void GetOccurrences_WhenMonthlyAnchorIsBeforeStart_StartsOnNextMonth()
    {
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Monthly,
            new DateOnly(2026, 1, 20),
            endDate: null,
            dayOfMonth: 5,
            throughDate: new DateOnly(2026, 3, 31));

        Assert.Equal(
            new[] { new DateOnly(2026, 2, 5), new DateOnly(2026, 3, 5) },
            occurrences);
    }

    [Fact]
    public void GetOccurrences_WhenEndDateIsEarlierThanThroughDate_StopsAtEndDate()
    {
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Monthly,
            new DateOnly(2026, 1, 10),
            endDate: new DateOnly(2026, 2, 28),
            dayOfMonth: 10,
            throughDate: new DateOnly(2026, 6, 30));

        Assert.Equal(
            new[] { new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 10) },
            occurrences);
    }

    [Fact]
    public void GetOccurrences_WhenYearly_RepeatsOnTheSameDayEachYear()
    {
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Yearly,
            new DateOnly(2026, 5, 15),
            endDate: null,
            dayOfMonth: 15,
            throughDate: new DateOnly(2028, 12, 31));

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 5, 15),
                new DateOnly(2027, 5, 15),
                new DateOnly(2028, 5, 15)
            },
            occurrences);
    }

    [Fact]
    public void GetOccurrences_WhenFinalDateIsBeforeStart_ReturnsEmpty()
    {
        var occurrences = RecurringDateCalculator.GetOccurrences(
            RecurringFrequency.Monthly,
            new DateOnly(2026, 5, 1),
            endDate: null,
            dayOfMonth: 1,
            throughDate: new DateOnly(2026, 4, 30));

        Assert.Empty(occurrences);
    }
}
