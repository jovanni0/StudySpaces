using System.Diagnostics;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Errors;


public abstract record ConfirmReservationError
{
    private ConfirmReservationError()
    { }


    public sealed record Validation(IReadOnlyList<ValidationError> Errors) : ConfirmReservationError;
    public sealed record AlreadyDecided(ReservationId ReservationId, string CurrentStatus) : ConfirmReservationError;
    public sealed record NotPending(ReservationId ReservationId, string CurrentStatus) : ConfirmReservationError;
    public sealed record UnknownLibrarian(string? LibrarianId) : ConfirmReservationError;


    public IReadOnlyList<string> ToMessages() => this switch
    {
        Validation e => [.. e.Errors.Select(error => error.ToMessage())],
        AlreadyDecided e => [$"Reservation {e.ReservationId} already has status {e.CurrentStatus}"],
        NotPending e => [$"Reservation {e.ReservationId} is not awaiting approval (status: {e.CurrentStatus})"],
        UnknownLibrarian e => [$"Unknown librarian ({e.LibrarianId ?? "<missing>"})"],
        _ => throw new UnreachableException(),
    };


    public sealed override string ToString() => string.Join(Environment.NewLine, ToMessages());
}
