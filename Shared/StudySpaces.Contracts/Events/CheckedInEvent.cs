using StudySpaces.Events;

namespace StudySpaces.Contracts.Events;



public sealed record CheckedInEvent(
    string ReservationId,
    string StudentId,
    string SpaceId,
    DateTimeOffset CheckedInAt,
    int MinutesLate
) : IIntegrationEvent
{
    public static string EventType => "study-spaces.checked-in.v1";
}
