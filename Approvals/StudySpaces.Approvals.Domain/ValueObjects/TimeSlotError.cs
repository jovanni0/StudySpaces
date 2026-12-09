using System.Diagnostics;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public abstract record TimeSlotError
{
    private TimeSlotError()
    { }


    public sealed record InvalidStart(string? Raw) : TimeSlotError;
    public sealed record InvalidEnd(string? Raw) : TimeSlotError;
    public sealed record EndNotAfterStart(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : TimeSlotError;
    public sealed record NotAligned(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : TimeSlotError;
    public sealed record SpansMultipleDays(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : TimeSlotError;


    public string ToMessage() => this switch
    {
        InvalidStart e => $"start is not a date: {e.Raw ?? "<missing>"}",
        InvalidEnd e => $"end is not a date: {e.Raw ?? "<missing>"}",
        EndNotAfterStart => "end must be after start",
        NotAligned => "start and end must be on the hour or half hour",
        SpansMultipleDays => "start and end must be on the same day",
        _ => throw new UnreachableException(),
    };
}
