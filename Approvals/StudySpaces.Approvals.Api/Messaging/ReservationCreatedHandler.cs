using StudySpaces.Approvals.Api.Mapping;
using StudySpaces.Approvals.Domain.Commands;
using StudySpaces.Approvals.Domain.Errors;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.Workflows;
using StudySpaces.Contracts;
using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Api.Messaging;


internal sealed partial class ReservationCreatedHandler(
    ConfirmReservationWorkflow workflow,
    IEventSender events,
    ILogger<ReservationCreatedHandler> logger) : IEventHandler<ReservationCreatedEvent>
{
    public async Task<EventProcessingResult> HandleAsync(
        ReservationCreatedEvent @event,
        CancellationToken cancellationToken)
    {
        Result<ApprovalRequest, ConfirmReservationError> result = await workflow.ExecuteAsync(
            new ConfirmReservationCommand(
                @event.ReservationId,
                @event.StudentId,
                @event.SpaceId,
                @event.SpaceType,
                @event.StartsAt.ToString("O"),
                @event.EndsAt.ToString("O"),
                null),
            cancellationToken);

        return await result.Match<Task<EventProcessingResult>>(
            async approval =>
            {
                switch (approval)
                {
                    case ApprovalRequest.Approved approved:
                        await events.SendAsync(Topics.Approvals, approved.ToIntegrationEvent(), cancellationToken);
                        break;
                    case ApprovalRequest.Pending pending:
                        await events.SendAsync(Topics.Approvals, pending.ToIntegrationEvent(), cancellationToken);
                        break;
                    default:
                        throw new InvalidOperationException($"Unexpected approval state {approval.GetType().Name}.");
                }

                return EventProcessingResult.Completed;
            },
            error =>
            {
                if (error is ConfirmReservationError.AlreadyDecided)
                {
                    return Task.FromResult(EventProcessingResult.Completed);
                }

                LogInvalidReservation(logger, @event.ReservationId, error);
                return Task.FromResult(EventProcessingResult.Failed);
            });
    }


    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not process reservation {ReservationId} for approval: {Error}")]
    private static partial void LogInvalidReservation(
        ILogger logger,
        string reservationId,
        ConfirmReservationError error);
}
