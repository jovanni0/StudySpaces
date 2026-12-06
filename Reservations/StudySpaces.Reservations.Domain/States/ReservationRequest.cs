using System.Diagnostics;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.States;



public abstract record ReservationRequest
{
    private ReservationRequest()
    { }


    /**
     *  The request just like it was received, as raw text.
     */
    public sealed record Unvalidated(
        string? StudentId,
        string? SpaceId,
        string? StartsAt,
        string? EndsAt,
        string? Participants,
        IReadOnlyList<string?> RequiredEquipment
    ) : ReservationRequest;


    /**
     *  Every field becomes a value object. Rules are NOT checked yet.
     */
    public sealed record Validated(
        StudentId StudentId,
        Space Space,
        TimeSlot TimeSlot,
        Participants Participants,
        IReadOnlySet<Equipment> RequiredEquipment
    ) : ReservationRequest;


    /**
     *  Request where the rules are respected. Time interval availability is NOT checked yet.
     */
    public sealed record Checked(
        StudentId StudentId,
        Space Space,
        TimeSlot TimeSlot,
        Participants Participants
    ) : ReservationRequest;


    /**
     *  Time interval was open.
     */
    public sealed record Created(
        ReservationId Id,
        StudentId StudentId,
        Space Space,
        TimeSlot TimeSlot,
        Participants Participants,
        DateTimeOffset CreatedAt
    ) : ReservationRequest;


    public TResult Match<TResult>(
        Func<Unvalidated, TResult> unvalidated,
        Func<Validated, TResult> validated,
        Func<Checked, TResult> @checked,
        Func<Created, TResult> created) => this switch
    {
        Unvalidated request => unvalidated(request),
        Validated request => validated(request),
        Checked request => @checked(request),
        Created request => created(request),
        _ => throw new UnreachableException(),
    };
}
