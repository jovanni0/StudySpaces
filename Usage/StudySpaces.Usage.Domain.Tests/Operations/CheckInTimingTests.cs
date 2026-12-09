using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.Operations;
using StudySpaces.Usage.Domain.States;
using Xunit;
using static StudySpaces.Usage.Domain.Tests.ResultAssert;
using static StudySpaces.Usage.Domain.Tests.TestData;

namespace StudySpaces.Usage.Domain.Tests.Operations;



// Fereastra: de la -10 la +15 minute
public sealed class CheckInTimingTests
{
    private static readonly CheckIn.Validated Validated = new(Attendance());

    [Fact]
    public void Eleven_minutes_before_start_is_too_early()
    {
        CheckInError.TooEarly error = Assert.IsType<CheckInError.TooEarly>(
            Error(Validated.CheckWindow(Window, StartsAt.AddMinutes(-11))));

        Assert.Equal(StartsAt.AddMinutes(-10), error.OpensAt);
    }

    [Theory]
    [InlineData(-10, 0)]
    [InlineData(0, 0)]
    [InlineData(7, 7)]
    [InlineData(15, 15)]
    public void Inside_the_window_is_timely_with_the_minutes_late(int offsetMinutes, int expectedLate) =>
        Assert.Equal(expectedLate, Ok(Validated.CheckWindow(Window, StartsAt.AddMinutes(offsetMinutes))).MinutesLate.Value);

    [Fact]
    public void Sixteen_minutes_after_start_is_too_late()
    {
        CheckInError.TooLate error = Assert.IsType<CheckInError.TooLate>(
            Error(Validated.CheckWindow(Window, StartsAt.AddMinutes(16))));

        Assert.Equal(StartsAt.AddMinutes(15), error.ClosedAt);
    }
}
