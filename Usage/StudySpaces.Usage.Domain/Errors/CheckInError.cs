using System.Diagnostics;
using System.Globalization;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Errors;



// Motivele pentru care un check-in este refuzat
public abstract record CheckInError
{
    private CheckInError()
    { }


    public sealed record Validation(IReadOnlyList<ValidationError> Errors) : CheckInError;
    public sealed record UnknownReservation(ReservationId ReservationId) : CheckInError;
    public sealed record NotYourReservation(ReservationId ReservationId, StudentId StudentId) : CheckInError;
    public sealed record AlreadyCheckedIn(ReservationId ReservationId, DateTimeOffset CheckedInAt) : CheckInError;
    public sealed record TooEarly(ReservationId ReservationId, DateTimeOffset OpensAt) : CheckInError;
    public sealed record TooLate(ReservationId ReservationId, DateTimeOffset ClosedAt) : CheckInError;


    public IReadOnlyList<string> ToMessages() => this switch
    {
        Validation e => [.. e.Errors.Select(error => error.ToMessage())],
        UnknownReservation e => [$"No confirmed reservation {e.ReservationId}"],
        NotYourReservation e => [$"Reservation {e.ReservationId} does not belong to {e.StudentId}"],
        AlreadyCheckedIn e => [Format($"Reservation {e.ReservationId} was already checked in at {e.CheckedInAt:yyyy-MM-dd HH:mm}")],
        TooEarly e => [Format($"Check-in for {e.ReservationId} opens at {e.OpensAt:yyyy-MM-dd HH:mm}")],
        TooLate e => [Format($"Check-in for {e.ReservationId} closed at {e.ClosedAt:yyyy-MM-dd HH:mm}")],
        _ => throw new UnreachableException(),
    };


    public sealed override string ToString() => string.Join(Environment.NewLine, ToMessages());


    private static string Format(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
