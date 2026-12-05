using System.Globalization;
using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public sealed record TimeSlot
{
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }


    /**
     *  TimeSlot
     */
    private TimeSlot(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        StartsAt = startsAt;
        EndsAt    = endsAt;
    }


    public DateOnly Date => DateOnly.FromDateTime(StartsAt.DateTime);
    public Duration Duration => Duration.Of(this);
    public bool Overlaps(TimeSlot other) => StartsAt < other.EndsAt && other.StartsAt < EndsAt;
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{StartsAt:yyyy-MM-dd HH:mm}–{EndsAt:HH:mm}");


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
        if (!TryParseMoment(startsAt, out DateTimeOffset start))
        {
            return new TimeSlotError.InvalidStart(startsAt);
        }

        if (!TryParseMoment(endsAt, out DateTimeOffset end))
        {
            return new TimeSlotError.InvalidEnd(endsAt);
        }

        return Create(start, end);
    }


    private static bool IsAligned(DateTimeOffset moment) =>
        moment.Minute % Duration.Granularity == 0 && moment.Second == 0 && moment.Millisecond == 0;


    private static bool TryParseMoment(string? raw, out DateTimeOffset moment) =>
        DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out moment);
}
