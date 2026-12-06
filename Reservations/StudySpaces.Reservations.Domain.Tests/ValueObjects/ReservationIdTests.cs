using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class ReservationIdTests
{
    [Fact]
    public void Create_rejects_the_empty_guid()
    {
        Error(ReservationId.Create(Guid.Empty));
    }

    [Theory]
    [InlineData("nu-e-guid")]
    [InlineData(null)]
    public void Parse_rejects_text_that_is_not_a_guid(string? raw)
    {
        Assert.Equal(raw, Error(ReservationId.Parse(raw)).Raw);
    }

    [Fact]
    public void Parse_reads_back_what_ToString_wrote()
    {
        ReservationId id = ReservationId.New();

        Assert.Equal(id, Ok(ReservationId.Parse(id.ToString())));
    }
}
