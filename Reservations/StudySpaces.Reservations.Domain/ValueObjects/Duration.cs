using System.Globalization;
using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public sealed record Duration
{
    public const int Granularity = 30;

    public static Duration Zero { get; } = new(0);

    public int Minutes { get; }


    /**
     *  Duration
     */
    private Duration(int minutes)
    {
        Minutes = minutes;
    }


    public static Result<Duration, InvalidDuration> Create(int minutes)
    {
        return minutes >= 0 && minutes % Granularity == 0
            ? new Duration(minutes)
            : new InvalidDuration(minutes);
    }


    public static Duration Of(TimeSlot slot)
    {
        return new((int)(slot.EndsAt - slot.StartsAt).TotalMinutes);
    }


    public Duration Add(Duration other) => new(Minutes + other.Minutes);
    public bool IsLongerThan(Duration other) => Minutes > other.Minutes;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Minutes} min");
}
