using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Messaging;



internal sealed class ReservationConfirmedHandler(IReservationsRepository reservations, ILogger<ReservationConfirmedHandler> logger)
    : IEventHandler<ReservationConfirmedEvent>
{
    public Task<EventProcessingResult> HandleAsync(ReservationConfirmedEvent @event, CancellationToken cancellationToken) =>
        ReservationStatusUpdate.ApplyAsync(reservations, @event.ReservationId, ReservationStatus.Confirmed, logger, cancellationToken);
}
