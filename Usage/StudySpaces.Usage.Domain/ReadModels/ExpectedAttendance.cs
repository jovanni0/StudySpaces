using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.ReadModels;



// Copia locală a unei rezervări confirmate
public sealed record ExpectedAttendance(
    ReservationId ReservationId,
    StudentId StudentId,
    SpaceId SpaceId,
    TimeSlot TimeSlot);
