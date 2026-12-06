using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Messaging;



internal sealed class CheckedInHandler(IReservationsRepository reservations, ILogger<CheckedInHandler> logger)
    : IEventHandler<CheckedInEvent>
{
    public Task<EventProcessingResult> HandleAsync(CheckedInEvent @event, CancellationToken cancellationToken) =>
        ReservationStatusUpdate.ApplyAsync(reservations, @event.ReservationId, ReservationStatus.Used, logger, cancellationToken);
}
