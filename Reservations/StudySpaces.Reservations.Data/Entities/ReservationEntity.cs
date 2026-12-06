namespace StudySpaces.Reservations.Data.Entities;



public sealed class ReservationEntity
{
    public Guid ReservationId { get; set; }
    public required string StudentId { get; set; }
    public required string SpaceId { get; set; }
    public SpaceEntity Space { get; set; } = null!;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int Participants { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
