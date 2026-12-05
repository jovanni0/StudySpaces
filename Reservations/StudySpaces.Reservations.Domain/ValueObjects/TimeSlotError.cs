namespace StudySpaces.Reservations.Domain.ValueObjects;



public abstract record TimeSlotError
{
    private TimeSlotError()
    { }


    /**
     *  Start date is not a valid date.
     */
    public sealed record InvalidStart(string? Raw) : TimeSlotError;


    /**
     *  End date is not a valid date.
     */
    public sealed record InvalidEnd(string? Raw) : TimeSlotError;


    /**
     *  End date is not after start date.
     */
    public sealed record EndNotAfterStart(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : TimeSlotError;


    /**
     *  Start date or end date are not 30min aligned.
     */
    public sealed record NotAligned(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : TimeSlotError;


    /**
     *  The interval spans multiple days.
     */
    public sealed record SpansMultipleDays(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : TimeSlotError;
}
