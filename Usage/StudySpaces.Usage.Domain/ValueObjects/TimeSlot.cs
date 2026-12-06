using System.Globalization;
using StudySpaces.Functional;

namespace StudySpaces.Usage.Domain.ValueObjects;



// Intervalul rezervării
public sealed record TimeSlot
{
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }


    private TimeSlot(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        StartsAt = startsAt;
        EndsAt = endsAt;
    }


    public static Result<TimeSlot, InvalidTimeSlot> Create(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        return endsAt > startsAt
            ? new TimeSlot(startsAt, endsAt)
            : new InvalidTimeSlot(startsAt, endsAt);
    }


    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{StartsAt:yyyy-MM-dd HH:mm}–{EndsAt:HH:mm}");
}



public sealed record InvalidTimeSlot(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
