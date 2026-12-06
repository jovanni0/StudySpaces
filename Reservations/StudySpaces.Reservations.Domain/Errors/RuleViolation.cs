using System.Diagnostics;
using System.Globalization;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Errors;




public abstract record RuleViolation
{
    private RuleViolation()
    { }


    public sealed record DailyLimitExceeded(SpaceType SpaceType, Duration AlreadyReserved, Duration Requested, Duration Limit) : RuleViolation;
    public sealed record CapacityExceeded(Participants Participants, int Capacity) : RuleViolation;
    public sealed record TooFewParticipants(Participants Participants, int Minimum) : RuleViolation;
    public sealed record MissingEquipment(IReadOnlyList<Equipment> Missing) : RuleViolation;


    public string Code => GetType().Name;


    public string ToMessage()
    {
        return this switch
        {
            DailyLimitExceeded e => string.Create(CultureInfo.InvariantCulture,
                $"Daily limit for {e.SpaceType} spaces is {e.Limit}; already reserved {e.AlreadyReserved}, requested {e.Requested}"),
            CapacityExceeded e => string.Create(CultureInfo.InvariantCulture,
                $"{e.Participants} participants do not fit in a space for {e.Capacity}"),
            TooFewParticipants e => string.Create(CultureInfo.InvariantCulture,
                $"Group spaces need at least {e.Minimum} participants, got {e.Participants}"),
            MissingEquipment e => $"Space lacks: {string.Join(", ", e.Missing)}",
            _ => throw new UnreachableException(),
        };
    }
}
