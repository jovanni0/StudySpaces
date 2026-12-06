using System.Diagnostics;
using System.Globalization;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Errors;

public abstract record CreateReservationError
{
    private CreateReservationError()
    { }


    public sealed record Validation(IReadOnlyList<ValidationError> Errors) : CreateReservationError;
    public sealed record StudentBlocked(StudentId StudentId, DateTimeOffset BlockedUntil) : CreateReservationError;
    public sealed record RulesViolated(IReadOnlyList<RuleViolation> Violations) : CreateReservationError;
    public sealed record SlotUnavailable(SpaceId SpaceId, TimeSlot TimeSlot, IReadOnlyList<ReservationId> Conflicts) : CreateReservationError;


    public IReadOnlyList<string> ToMessages() => this switch
    {
        Validation e => [.. e.Errors.Select(error => error.ToMessage())],
        StudentBlocked e => [string.Create(CultureInfo.InvariantCulture,
            $"Student {e.StudentId} is blocked until {e.BlockedUntil:yyyy-MM-dd HH:mm}")],
        RulesViolated e => [.. e.Violations.Select(violation => violation.ToMessage())],
        SlotUnavailable e => [$"Space {e.SpaceId} is already reserved during {e.TimeSlot}"],
        _ => throw new UnreachableException(),
    };


    public sealed override string ToString() => string.Join(Environment.NewLine, ToMessages());
}
