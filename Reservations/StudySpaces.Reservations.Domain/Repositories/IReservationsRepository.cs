using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Repositories;



public interface IReservationsRepository
{
    Task<IReadOnlyList<ActiveReservation>> GetActiveAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    Task<Result<Unit, CreateReservationError.SlotUnavailable>> TryAddAsync(ReservationRequest.Created reservation, CancellationToken cancellationToken);

    Task<StatusUpdateOutcome> AdvanceStatusAsync(ReservationId reservationId, ReservationStatus target, CancellationToken cancellationToken);
}
