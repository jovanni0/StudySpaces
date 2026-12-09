using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Events;



// Evenimentul produs de un check-in reușit
public sealed record CheckedIn(
    ReservationId ReservationId,
    StudentId StudentId,
    SpaceId SpaceId,
    TimeSlot TimeSlot,
    DateTimeOffset CheckedInAt,
    MinutesLate MinutesLate);
