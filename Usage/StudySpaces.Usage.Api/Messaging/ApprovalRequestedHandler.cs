using StudySpaces.Contracts.Events;
using StudySpaces.Events;

namespace StudySpaces.Usage.Api.Messaging;



// Ignoră ApprovalRequested ca să nu ajungă la mesaje moarte
internal sealed class ApprovalRequestedHandler : IEventHandler<ApprovalRequestedEvent>
{
    public Task<EventProcessingResult> HandleAsync(ApprovalRequestedEvent @event, CancellationToken cancellationToken) =>
        Task.FromResult(EventProcessingResult.Completed);
}
