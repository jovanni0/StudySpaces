namespace StudySpaces.Reservations.Domain.Commands;



public sealed record CreateReservationCommand(
    string? StudentId,
    string? SpaceId,
    string? StartsAt,
    string? EndsAt,
    string? Participants,
    IReadOnlyList<string?> RequiredEquipment);
