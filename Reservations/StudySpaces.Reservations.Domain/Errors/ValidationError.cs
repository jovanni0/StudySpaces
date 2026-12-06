using System.Diagnostics;
using System.Globalization;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Errors;



public abstract record ValidationError
{
    private ValidationError()
    { }


    public sealed record InvalidStudentId(string? Raw) : ValidationError;
    public sealed record InvalidSpaceId(string? Raw) : ValidationError;
    public sealed record UnknownSpace(SpaceId SpaceId) : ValidationError;
    public sealed record InvalidTimeSlot(TimeSlotError Error) : ValidationError;
    public sealed record SlotInPast(TimeSlot TimeSlot) : ValidationError;
    public sealed record TooFarAhead(TimeSlot TimeSlot, DateTimeOffset LatestStart) : ValidationError;
    public sealed record InvalidParticipants(ParticipantsError Error) : ValidationError;
    public sealed record UnknownEquipment(IReadOnlyList<string?> Unknown) : ValidationError;

    public string Code => GetType().Name;


    public string ToMessage()
    {
        return this switch
        {
            InvalidStudentId e => $"Invalid student id ({e.Raw ?? "<missing>"})",
            InvalidSpaceId e => $"Invalid space id ({e.Raw ?? "<missing>"})",
            UnknownSpace e => $"Space not found ({e.SpaceId})",
            InvalidTimeSlot e => $"Invalid time slot ({Describe(e.Error)})",
            SlotInPast e => $"Time slot is in the past ({e.TimeSlot})",
            TooFarAhead e => string.Create(CultureInfo.InvariantCulture,
                $"Time slot starts too far ahead ({e.TimeSlot}); latest allowed start is {e.LatestStart:yyyy-MM-dd HH:mm}"),
            InvalidParticipants e => $"Invalid number of participants ({Describe(e.Error)})",
            UnknownEquipment e => $"Unknown equipment: {string.Join(", ", e.Unknown.Select(raw => raw ?? "<missing>"))}",
            _ => throw new UnreachableException(),
        };
    }


    private static string Describe(TimeSlotError error)
    {
        return error switch
        {
            TimeSlotError.InvalidStart e => $"start is not a date: {e.Raw ?? "<missing>"}",
            TimeSlotError.InvalidEnd e => $"end is not a date: {e.Raw ?? "<missing>"}",
            TimeSlotError.EndNotAfterStart => "end must be after start",
            TimeSlotError.NotAligned => "start and end must be on the hour or half hour",
            TimeSlotError.SpansMultipleDays => "start and end must be on the same day",
            _ => throw new UnreachableException(),
        };
    }


    private static string Describe(ParticipantsError error)
    {
        return error switch
        {
            ParticipantsError.NotANumber e => $"not a whole number: {e.Raw ?? "<missing>"}",
            ParticipantsError.TooFew e => string.Create(CultureInfo.InvariantCulture, $"must be at least {Participants.Minimum}, got {e.Value}"),
            _ => throw new UnreachableException(),
        };
    }
}
