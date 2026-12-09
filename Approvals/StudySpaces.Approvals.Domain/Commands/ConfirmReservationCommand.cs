namespace StudySpaces.Approvals.Domain.Commands;


public sealed record ConfirmReservationCommand(
    string? ReservationId,
    string? StudentId,
    string? SpaceId,
    string? SpaceType,
    string? StartsAt,
    string? EndsAt,
    string? LibrarianId);
