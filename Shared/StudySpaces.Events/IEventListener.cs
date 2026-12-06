namespace StudySpaces.Events;

/// <summary>
/// Ascultă mesajele unor subscripții și le predă handler-ului potrivit. <see cref="StartAsync"/> poate fi apelat
/// pentru mai multe perechi topic–subscripție și e idempotent pentru fiecare (a doua chemare cu aceeași pereche
/// nu pornește un al doilea ascultător). Implementarea trebuie eliberată prin <see cref="IAsyncDisposable"/>.
/// </summary>
public interface IEventListener : IAsyncDisposable
{
    Task StartAsync(TopicName topic, SubscriptionName subscription, CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}
