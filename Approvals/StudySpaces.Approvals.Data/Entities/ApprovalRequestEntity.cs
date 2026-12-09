namespace StudySpaces.Approvals.Data.Entities;


public sealed class ApprovalRequestEntity
{
    public Guid ReservationId { get; set; }
    public required string StudentId { get; set; }
    public required string SpaceId { get; set; }
    public required string SpaceType { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int DurationMinutes { get; set; }
    public required string Status { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? RequestedAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? ReminderAt { get; set; }
}
