using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class IdentifierTests
{
    [Fact]
    public void StudentId_accepts_the_documented_format()
    {
        Assert.Equal("LM12345", Ok(StudentId.Create("LM12345")).Value);
    }

    [Theory]
    [InlineData("lm12345")]
    [InlineData("LM1234")]
    [InlineData("LM123456")]
    [InlineData(null)]
    public void StudentId_rejects_anything_else(string? raw)
    {
        Assert.Equal(raw, Error(StudentId.Create(raw)).Raw);
    }

    [Fact]
    public void SpaceId_accepts_the_documented_format()
    {
        Assert.Equal("S-101", Ok(SpaceId.Create("S-101")).Value);
    }

    [Theory]
    [InlineData("S101")]
    [InlineData("s-101")]
    [InlineData("S-1010")]
    [InlineData(null)]
    public void SpaceId_rejects_anything_else(string? raw)
    {
        Assert.Equal(raw, Error(SpaceId.Create(raw)).Raw);
    }
}
