using StudySpaces.Functional;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.States;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Operations;



// Pasul 1: Unvalidated -> Validated
public static class CheckInValidation
{
    extension(CheckIn.Unvalidated checkIn)
    {
        public Result<CheckIn.Validated, CheckInError> Validate(ExpectedAttendance? expected, DateTimeOffset? existingCheckIn) =>
            Result.Combine(
                    ParseReservationId(checkIn.ReservationId),
                    ParseStudentId(checkIn.StudentId),
                    (reservationId, studentId) => (reservationId, studentId))
                .MapError(errors => (CheckInError)new CheckInError.Validation(errors))
                .Bind(ids => Check(ids.reservationId, ids.studentId, expected, existingCheckIn));
    }


    private static Result<ReservationId, ValidationError> ParseReservationId(string? raw) =>
        ReservationId.Parse(raw).MapError(error => (ValidationError)new ValidationError.InvalidReservationId(error.Raw));


    private static Result<StudentId, ValidationError> ParseStudentId(string? raw) =>
        StudentId.Create(raw).MapError(error => (ValidationError)new ValidationError.InvalidStudentId(error.Raw));


    private static Result<CheckIn.Validated, CheckInError> Check(
        ReservationId reservationId,
        StudentId studentId,
        ExpectedAttendance? expected,
        DateTimeOffset? existingCheckIn)
    {
        if (expected is null || expected.ReservationId != reservationId)
        {
            return new CheckInError.UnknownReservation(reservationId);
        }

        if (expected.StudentId != studentId)
        {
            return new CheckInError.NotYourReservation(reservationId, studentId);
        }

        if (existingCheckIn is DateTimeOffset checkedInAt)
        {
            return new CheckInError.AlreadyCheckedIn(reservationId, checkedInAt);
        }

        return new CheckIn.Validated(expected);
    }
}
