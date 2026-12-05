using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class DurationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(240)]
    public void Create_accepts_non_negative_multiples_of_half_an_hour(int minutes)
    {
        Assert.Equal(minutes, Ok(Duration.Create(minutes)).Minutes);
    }

    [Theory]
    [InlineData(-30)]
    [InlineData(45)]
    public void Create_rejects_anything_else(int minutes)
    {
        Assert.Equal(minutes, Error(Duration.Create(minutes)).Minutes);
    }

    [Fact]
    public void Add_and_IsLongerThan_compare_minutes()
    {
        Duration oneHour = Ok(Duration.Create(60));
        Duration twoHours = Ok(Duration.Create(120));

        Assert.Equal(180, oneHour.Add(twoHours).Minutes);
        Assert.True(twoHours.IsLongerThan(oneHour));
        Assert.False(oneHour.IsLongerThan(oneHour));
    }
}
