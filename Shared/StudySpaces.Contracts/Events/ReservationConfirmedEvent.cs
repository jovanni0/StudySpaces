using StudySpaces.Events;

namespace StudySpaces.Contracts.Events;



public sealed record ReservationConfirmedEvent(
    string ReservationId,
    string StudentId,
    string SpaceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string ApprovedBy,
    DateTimeOffset ConfirmedAt,
    DateTimeOffset ReminderAt
) : IIntegrationEvent
{
    public static string EventType => "study-spaces.approval.confirmed.v1";
}
