namespace StudySpaces.Approvals.Api.Models;


public sealed record ApprovalResponse(
    Guid ReservationId,
    string StudentId,
    string SpaceId,
    string SpaceType,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    string? ApprovedBy,
    DateTimeOffset? RequestedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? ReminderAt);
