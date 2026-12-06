using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public static class EquipmentParser
{
    public static Result<Equipment, UnknownEquipment> Parse(string? raw)
    {
        return raw?.Trim().ToUpperInvariant() switch
        {
            "PROJECTOR" => Equipment.Projector,
            "WHITEBOARD" => Equipment.Whiteboard,
            "COMPUTER" => Equipment.Computer,
            _ => new UnknownEquipment(raw)
        };
    }
}
