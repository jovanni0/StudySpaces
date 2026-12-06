using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Events;



public sealed record ReservationCreated(
    ReservationId Id,
    StudentId StudentId,
    SpaceId SpaceId,
    SpaceType SpaceType,
    TimeSlot TimeSlot,
    Participants Participants,
    DateTimeOffset CreatedAt);
