using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public sealed record Duration
{
    public const int Granularity = 30;

    public int Minutes { get; }


    private Duration(int minutes) => Minutes = minutes;


    public static Result<Duration, InvalidDuration> Create(int minutes) =>
        minutes > 0 && minutes % Granularity == 0
            ? new Duration(minutes)
            : new InvalidDuration(minutes);


    public static Duration Of(TimeSlot slot) =>
        new((int)(slot.EndsAt - slot.StartsAt).TotalMinutes);

    public bool IsAtMost(Duration other) => Minutes <= other.Minutes;
}
