using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Tests.Workflows;



internal sealed class RecordingReservationsRepository(
    IReadOnlyList<ActiveReservation> active, bool loseTheRaceOnSave = false) : IReservationsRepository
{
    public List<ReservationRequest.Created> Saved { get; } = [];



    public RecordingReservationsRepository()
        : this([])
    {
    }


    public Task<IReadOnlyList<ActiveReservation>> GetActiveAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        Task.FromResult(active);


    public Task<Result<Unit, CreateReservationError.SlotUnavailable>> TryAddAsync(
        ReservationRequest.Created reservation, CancellationToken cancellationToken)
    {
        if (loseTheRaceOnSave)
        {
            return Task.FromResult(Result.Error<Unit, CreateReservationError.SlotUnavailable>(
                new CreateReservationError.SlotUnavailable(reservation.Space.Id, reservation.TimeSlot, [])));
        }

        Saved.Add(reservation);
        return Task.FromResult(Result.Ok<Unit, CreateReservationError.SlotUnavailable>(Unit.Value));
    }


    public Task<StatusUpdateOutcome> AdvanceStatusAsync(
        ReservationId reservationId, ReservationStatus target, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Workflow-ul de creare nu schimbă statusuri.");
}
