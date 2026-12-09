using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Events;


public sealed record ReservationConfirmed(
    ReservationId ReservationId,
    StudentId StudentId,
    SpaceId SpaceId,
    TimeSlot TimeSlot,
    ApprovedBy ApprovedBy,
    DateTimeOffset ConfirmedAt,
    DateTimeOffset ReminderAt);
