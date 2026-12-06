using StudySpaces.Functional;
using StudySpaces.Usage.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Usage.Domain.Tests.ResultAssert;

namespace StudySpaces.Usage.Domain.Tests.ValueObjects;



public sealed class ValueObjectTests
{
    [Theory]
    [InlineData("LM12345", true)]
    [InlineData("LM1234", false)]
    [InlineData("lm12345", false)]
    [InlineData(null, false)]
    public void StudentId_accepts_only_LM_followed_by_five_digits(string? raw, bool valid) =>
        Assert.Equal(valid, StudentId.Create(raw).IsOk);

    [Theory]
    [InlineData("01a24c97-439c-7dbd-bb83-f0937b3b836f", true)]
    [InlineData("00000000-0000-0000-0000-000000000000", false)]
    [InlineData("abc", false)]
    public void ReservationId_accepts_only_non_empty_guids(string raw, bool valid) =>
        Assert.Equal(valid, ReservationId.Parse(raw).IsOk);

    [Fact]
    public void TimeSlot_rejects_an_end_not_after_start()
    {
        DateTimeOffset start = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        Error(TimeSlot.Create(start, start));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(7, 7)]
    public void MinutesLate_is_never_negative(int offsetMinutes, int expected)
    {
        DateTimeOffset start = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        Assert.Equal(expected, MinutesLate.Between(start, start.AddMinutes(offsetMinutes)).Value);
    }
}
