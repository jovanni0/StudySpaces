namespace StudySpaces.Usage.Domain.Commands;



// Comanda de check-in trimisă de student
public sealed record CheckInCommand(string? ReservationId, string? StudentId);
