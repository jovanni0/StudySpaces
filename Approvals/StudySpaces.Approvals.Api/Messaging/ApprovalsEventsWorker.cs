using StudySpaces.Contracts;
using StudySpaces.Events;

namespace StudySpaces.Approvals.Api.Messaging;


internal sealed class ApprovalsEventsWorker(IEventListener listener) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await listener.StartAsync(Topics.Reservations, Subscriptions.Approvals, stoppingToken);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
    }


    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await listener.StopAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
