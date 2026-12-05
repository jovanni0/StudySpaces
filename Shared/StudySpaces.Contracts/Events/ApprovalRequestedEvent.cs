using StudySpaces.Events;

namespace StudySpaces.Contracts.Events;



public sealed record ApprovalRequestedEvent(
    string ReservationId,
    string StudentId,
    string SpaceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int DurationMinutes,
    DateTimeOffset RequestedAt
) : IIntegrationEvent
{
    public static string EventType => "study-spaces.approval.requested.v1";
}
