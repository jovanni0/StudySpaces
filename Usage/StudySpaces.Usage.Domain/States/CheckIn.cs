using System.Diagnostics;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.States;



// Stările check-in-ului
public abstract record CheckIn
{
    private CheckIn()
    { }


    /**
     *  Cererea exact cum a venit, ca text.
     */
    public sealed record Unvalidated(string? ReservationId, string? StudentId) : CheckIn;


    /**
     *  Rezervarea există, e confirmată, e a studentului și nu are încă check-in. Ora NU e verificată încă.
     */
    public sealed record Validated(ExpectedAttendance Attendance) : CheckIn;


    /**
     *  Studentul a venit în fereastra de check-in.
     */
    public sealed record Timely(ExpectedAttendance Attendance, MinutesLate MinutesLate) : CheckIn;


    /**
     *  Prezența înregistrată, cu ora check-in-ului.
     */
    public sealed record Recorded(ExpectedAttendance Attendance, MinutesLate MinutesLate, DateTimeOffset CheckedInAt) : CheckIn;


    public TResult Match<TResult>(
        Func<Unvalidated, TResult> unvalidated,
        Func<Validated, TResult> validated,
        Func<Timely, TResult> timely,
        Func<Recorded, TResult> recorded) => this switch
    {
        Unvalidated checkIn => unvalidated(checkIn),
        Validated checkIn => validated(checkIn),
        Timely checkIn => timely(checkIn),
        Recorded checkIn => recorded(checkIn),
        _ => throw new UnreachableException(),
    };
}
