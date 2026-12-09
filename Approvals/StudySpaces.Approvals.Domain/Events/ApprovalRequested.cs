using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Events;


public sealed record ApprovalRequested(
    ReservationId ReservationId,
    StudentId StudentId,
    SpaceId SpaceId,
    TimeSlot TimeSlot,
    Duration Duration,
    DateTimeOffset RequestedAt);
