namespace StudySpaces.Usage.Api.Models;



public sealed record CheckInResponse(
    Guid ReservationId,
    string StudentId,
    string SpaceId,
    DateTimeOffset CheckedInAt,
    int MinutesLate
);
