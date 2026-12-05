using StudySpaces.Events;

namespace StudySpaces.Contracts.Events;



public sealed record ReservationCreatedEvent(
    string ReservationId,
    string StudentId,
    string SpaceId,
    string SpaceType,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Participants,
    DateTimeOffset CreatedAt
) : IIntegrationEvent
{
    public static string EventType => "study-spaces.reservation.created.v1";
}
