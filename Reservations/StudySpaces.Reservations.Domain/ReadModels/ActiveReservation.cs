using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.ReadModels;



public sealed record ActiveReservation(
    ReservationId Id,
    StudentId StudentId,
    SpaceId SpaceId,
    SpaceType SpaceType,
    TimeSlot TimeSlot);
