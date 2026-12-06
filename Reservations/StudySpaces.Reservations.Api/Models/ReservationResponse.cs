namespace StudySpaces.Reservations.Api.Models;



public sealed record ReservationResponse(
    Guid ReservationId,
    string StudentId,
    string SpaceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Participants,
    string Status,
    DateTimeOffset CreatedAt
);
