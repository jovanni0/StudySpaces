using StudySpaces.Contracts;
using StudySpaces.Events;

namespace StudySpaces.Reservations.Api.Messaging;



internal sealed class ReservationsEventsWorker(IEventListener listener) : BackgroundService
{
    private static readonly (TopicName Topic, SubscriptionName Subscription)[] Sources =
    [
        (Topics.Approvals, Subscriptions.Reservations),
        (Topics.Usage, Subscriptions.Reservations),
    ];



    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        foreach ((TopicName topic, SubscriptionName subscription) in Sources)
        {
            await listener.StartAsync(topic, subscription, stoppingToken);
        }

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
    }


    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await listener.StopAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
