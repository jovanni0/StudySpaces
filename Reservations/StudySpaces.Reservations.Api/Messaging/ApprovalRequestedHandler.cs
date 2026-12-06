using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Messaging;



internal sealed class ApprovalRequestedHandler(IReservationsRepository reservations, ILogger<ApprovalRequestedHandler> logger)
    : IEventHandler<ApprovalRequestedEvent>
{
    public Task<EventProcessingResult> HandleAsync(ApprovalRequestedEvent @event, CancellationToken cancellationToken) =>
        ReservationStatusUpdate.ApplyAsync(reservations, @event.ReservationId, ReservationStatus.PendingApproval, logger, cancellationToken);
}
