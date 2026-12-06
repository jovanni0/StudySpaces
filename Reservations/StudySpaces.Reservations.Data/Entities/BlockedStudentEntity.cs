namespace StudySpaces.Reservations.Data.Entities;



public sealed class BlockedStudentEntity
{
    public required string StudentId { get; set; }
    public DateTimeOffset BlockedUntil { get; set; }
}
