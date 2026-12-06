namespace StudySpaces.Reservations.Api.Models;



public sealed record CreateReservationRequest(
    string? StudentId,
    string? SpaceId,
    string? StartsAt,
    string? EndsAt,
    int? Participants,
    IReadOnlyList<string?>? RequiredEquipment
);
