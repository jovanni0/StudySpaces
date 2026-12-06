namespace StudySpaces.Reservations.Data.Queries;



public sealed record ReservationRow(
    Guid ReservationId,
    string StudentId,
    string SpaceId,
    string SpaceName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Participants,
    string Status,
    DateTimeOffset CreatedAt
);
