namespace StudySpaces.Usage.Data.Entities;



public sealed class ExpectedAttendanceEntity
{
    public Guid ReservationId { get; set; }
    public required string StudentId { get; set; }
    public required string SpaceId { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
}
