using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.ValueObjects;



public sealed class EquipmentParserTests
{
    [Theory]
    [InlineData("Projector", Equipment.Projector)]
    [InlineData("whiteboard", Equipment.Whiteboard)]
    [InlineData(" COMPUTER ", Equipment.Computer)]
    public void Parse_accepts_known_names_in_any_case(string raw, Equipment expected)
    {
        Assert.Equal(expected, Ok(EquipmentParser.Parse(raw)));
    }

    [Theory]
    [InlineData("Printer")]
    [InlineData("1")] // Enum.TryParse ar fi acceptat asta
    [InlineData("")]
    [InlineData(null)]
    public void Parse_rejects_anything_else(string? raw)
    {
        Assert.Equal(raw, Error(EquipmentParser.Parse(raw)).Raw);
    }
}
