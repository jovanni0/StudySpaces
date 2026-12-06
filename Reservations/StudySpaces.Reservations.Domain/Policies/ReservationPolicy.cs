using System.Diagnostics;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Policies;



public sealed record ReservationPolicy(
    TimeSpan BookingWindow,
    Duration IndividualDailyLimit,
    Duration GroupDailyLimit,
    int MinGroupParticipants)
{
    public Duration DailyLimitFor(SpaceType type)
    {
        return type switch
        {
            SpaceType.Individual => IndividualDailyLimit,
            SpaceType.Group => GroupDailyLimit,
            _ => throw new UnreachableException(),
        };
    }
}
