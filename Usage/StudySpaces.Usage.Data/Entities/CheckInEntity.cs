namespace StudySpaces.Usage.Data.Entities;



public sealed class CheckInEntity
{
    public Guid ReservationId { get; set; }
    public required string StudentId { get; set; }
    public DateTimeOffset CheckedInAt { get; set; }
    public int MinutesLate { get; set; }
}
