using System.Globalization;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public sealed record TimeSlot
{
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }


    private TimeSlot(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        StartsAt = startsAt;
        EndsAt = endsAt;
    }


    public static Result<TimeSlot, TimeSlotError> Create(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (endsAt <= startsAt)
        {
            return new TimeSlotError.EndNotAfterStart(startsAt, endsAt);
        }

        if (!IsAligned(startsAt) || !IsAligned(endsAt))
        {
            return new TimeSlotError.NotAligned(startsAt, endsAt);
        }

        if (startsAt.Date != endsAt.Date)
        {
            return new TimeSlotError.SpansMultipleDays(startsAt, endsAt);
        }

        return new TimeSlot(startsAt, endsAt);
    }


    public static Result<TimeSlot, TimeSlotError> Parse(string? startsAt, string? endsAt)
    {
        if (!DateTimeOffset.TryParse(startsAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset start))
        {
            return new TimeSlotError.InvalidStart(startsAt);
        }

        if (!DateTimeOffset.TryParse(endsAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset end))
        {
            return new TimeSlotError.InvalidEnd(endsAt);
        }

        return Create(start, end);
    }


    private static bool IsAligned(DateTimeOffset moment) =>
        moment.Minute % Duration.Granularity == 0 && moment.Second == 0 && moment.Millisecond == 0;
}
