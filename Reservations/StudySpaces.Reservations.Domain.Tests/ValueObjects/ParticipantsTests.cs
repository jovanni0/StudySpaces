using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class ParticipantsTests
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData("8", 8)]
    public void Parse_accepts_positive_numbers(string raw, int expected)
    {
        Assert.Equal(expected, Ok(Participants.Parse(raw)).Value);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("-3", -3)]
    public void Parse_rejects_numbers_below_the_minimum(string raw, int expected)
    {
        ParticipantsError.TooFew error = Assert.IsType<ParticipantsError.TooFew>(Error(Participants.Parse(raw)));
        Assert.Equal(expected, error.Value);
    }

    [Theory]
    [InlineData("doi")]
    [InlineData("2.5")]
    [InlineData("")]
    [InlineData(null)]
    public void Parse_rejects_text_that_is_not_an_integer(string? raw)
    {
        ParticipantsError.NotANumber error = Assert.IsType<ParticipantsError.NotANumber>(Error(Participants.Parse(raw)));
        Assert.Equal(raw, error.Raw);
    }
}
