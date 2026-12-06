using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class TimeSlotTests
{
    [Fact]
    public void Parse_accepts_an_aligned_interval_on_the_same_day()
    {
        TimeSlot slot = Ok(TimeSlot.Parse("2026-12-08T10:00:00+02:00", "2026-12-08T11:30:00+02:00"));

        Assert.Equal(new DateOnly(2026, 12, 8), slot.Date);
        Assert.Equal(90, slot.Duration.Minutes);
    }

    [Theory]
    [InlineData("2026-12-08T12:00:00+02:00", "2026-12-08T10:00:00+02:00")]
    [InlineData("2026-12-08T10:00:00+02:00", "2026-12-08T10:00:00+02:00")]
    public void Parse_rejects_an_end_that_is_not_after_the_start(string start, string end)
    {
        Assert.IsType<TimeSlotError.EndNotAfterStart>(Error(TimeSlot.Parse(start, end)));
    }

    [Theory]
    [InlineData("2026-12-08T10:15:00+02:00", "2026-12-08T11:00:00+02:00")]
    [InlineData("2026-12-08T10:00:00+02:00", "2026-12-08T11:45:00+02:00")]
    [InlineData("2026-12-08T10:00:30+02:00", "2026-12-08T11:00:00+02:00")]
    public void Parse_rejects_moments_that_are_not_on_the_half_hour(string start, string end)
    {
        Assert.IsType<TimeSlotError.NotAligned>(Error(TimeSlot.Parse(start, end)));
    }

    [Fact]
    public void Parse_rejects_an_interval_that_crosses_midnight()
    {
        Assert.IsType<TimeSlotError.SpansMultipleDays>(
            Error(TimeSlot.Parse("2026-12-08T23:00:00+02:00", "2026-12-09T01:00:00+02:00")));
    }

    [Theory]
    [InlineData("mâine la 10", "2026-12-08T11:00:00+02:00")]
    [InlineData(null, "2026-12-08T11:00:00+02:00")]
    public void Parse_rejects_a_start_that_is_not_a_date(string? start, string end)
    {
        TimeSlotError.InvalidStart error = Assert.IsType<TimeSlotError.InvalidStart>(Error(TimeSlot.Parse(start, end)));
        Assert.Equal(start, error.Raw);
    }

    [Theory]
    [InlineData("10:00", "11:00", "11:00", "12:00", false)] // se ating, nu se suprapun
    [InlineData("10:00", "12:00", "11:00", "13:00", true)]  // se suprapun parțial
    [InlineData("10:00", "13:00", "11:00", "12:00", true)]  // unul îl conține pe celălalt
    [InlineData("10:00", "11:00", "12:00", "13:00", false)] // complet separate
    public void Overlaps_is_true_only_when_the_intervals_share_time(
        string firstStart, string firstEnd, string secondStart, string secondEnd, bool expected)
    {
        TimeSlot first = At(firstStart, firstEnd);
        TimeSlot second = At(secondStart, secondEnd);

        Assert.Equal(expected, first.Overlaps(second));
        Assert.Equal(expected, second.Overlaps(first));
    }

    private static TimeSlot At(string start, string end) =>
        Ok(TimeSlot.Parse($"2026-12-08T{start}:00+02:00", $"2026-12-08T{end}:00+02:00"));
}
