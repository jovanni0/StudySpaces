using System.Diagnostics;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Errors;


public abstract record ValidationError
{
    private ValidationError()
    { }


    public sealed record InvalidReservationId(string? Raw) : ValidationError;
    public sealed record InvalidStudentId(string? Raw) : ValidationError;
    public sealed record InvalidSpaceId(string? Raw) : ValidationError;
    public sealed record InvalidSpaceType(string? Raw) : ValidationError;
    public sealed record InvalidTimeSlot(TimeSlotError Error) : ValidationError;

    public string Code => GetType().Name;

    public string ToMessage() => this switch
    {
        InvalidReservationId e => $"Invalid reservation id ({e.Raw ?? "<missing>"})",
        InvalidStudentId e => $"Invalid student id ({e.Raw ?? "<missing>"})",
        InvalidSpaceId e => $"Invalid space id ({e.Raw ?? "<missing>"})",
        InvalidSpaceType e => $"Invalid space type ({e.Raw ?? "<missing>"})",
        InvalidTimeSlot e => $"Invalid time slot ({e.Error.ToMessage()})",
        _ => throw new UnreachableException(),
    };
}
