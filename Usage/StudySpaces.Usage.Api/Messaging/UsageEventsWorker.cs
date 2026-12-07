using StudySpaces.Contracts;
using StudySpaces.Events;

namespace StudySpaces.Usage.Api.Messaging;



// Ascultă topicul approvals
internal sealed class UsageEventsWorker(IEventListener listener) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await listener.StartAsync(Topics.Approvals, Subscriptions.Usage, stoppingToken);

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
    }


    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await listener.StopAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
