using StudySpaces.Approvals.Api.Mapping;
using StudySpaces.Approvals.Domain.Commands;
using StudySpaces.Approvals.Domain.Errors;
using StudySpaces.Approvals.Domain.Repositories;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Approvals.Domain.Workflows;
using StudySpaces.Contracts;
using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Api.Messaging;


internal sealed partial class ReservationCreatedHandler(
    ConfirmReservationWorkflow workflow,
    IApprovalRequestsRepository repository,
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
                await PublishAsync(approval, cancellationToken);
                return EventProcessingResult.Completed;
            },
            error =>
            {
                if (error is ConfirmReservationError.AlreadyDecided)
                {
                    // Redeliverare: decizia e deja salvată, dar evenimentul ei poate să nu fi plecat
                    // (publicarea a eșuat după salvare). Îl retrimitem; consumatorii sunt idempotenți.
                    return RepublishAsync(@event.ReservationId, cancellationToken);
                }

                LogInvalidReservation(logger, @event.ReservationId, error);
                return Task.FromResult(EventProcessingResult.Failed);
            });
    }


    private async Task<EventProcessingResult> RepublishAsync(string rawReservationId, CancellationToken cancellationToken)
    {
        if (ReservationId.Parse(rawReservationId) is not Result<ReservationId, InvalidReservationId>.Ok id
            || await repository.GetByReservationIdAsync(id.Value, cancellationToken) is not ApprovalRequest existing)
        {
            LogMissingDecision(logger, rawReservationId);
            return EventProcessingResult.Failed;
        }

        await PublishAsync(existing, cancellationToken);
        LogRepublished(logger, rawReservationId);
        return EventProcessingResult.Completed;
    }


    private Task PublishAsync(ApprovalRequest approval, CancellationToken cancellationToken) => approval switch
    {
        ApprovalRequest.Approved approved =>
            events.SendAsync(Topics.Approvals, approved.ToIntegrationEvent(), cancellationToken),
        ApprovalRequest.Pending pending =>
            events.SendAsync(Topics.Approvals, pending.ToIntegrationEvent(), cancellationToken),
        _ => throw new InvalidOperationException($"Unexpected approval state {approval.GetType().Name}."),
    };


    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not process reservation {ReservationId} for approval: {Error}")]
    private static partial void LogInvalidReservation(
        ILogger logger,
        string reservationId,
        ConfirmReservationError error);

    [LoggerMessage(Level = LogLevel.Information, Message = "Reservation {ReservationId} was already decided; its event was published again")]
    private static partial void LogRepublished(ILogger logger, string reservationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reservation {ReservationId} was reported as decided but no decision was found")]
    private static partial void LogMissingDecision(ILogger logger, string reservationId);
}
