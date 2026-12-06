namespace StudySpaces.Reservations.Data.Queries;



public interface IReservationsQuery
{
    Task<ReservationRow?> GetByIdAsync(Guid reservationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReservationRow>> GetByStudentAsync(string studentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AvailableSpaceRow>> GetAvailableSpacesAsync(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int? participants,
        IReadOnlyList<string> equipment,
        CancellationToken cancellationToken);
}
