namespace StudySpaces.Reservations.Data.Queries;



public sealed record AvailableSpaceRow(
    string SpaceId,
    string Name,
    string Type,
    int Capacity,
    IReadOnlyList<string> Equipment
);
