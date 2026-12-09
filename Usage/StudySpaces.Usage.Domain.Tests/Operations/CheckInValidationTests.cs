using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.Operations;
using StudySpaces.Usage.Domain.States;
using Xunit;
using static StudySpaces.Usage.Domain.Tests.ResultAssert;
using static StudySpaces.Usage.Domain.Tests.TestData;

namespace StudySpaces.Usage.Domain.Tests.Operations;



public sealed class CheckInValidationTests
{
    [Fact]
    public void Validate_reports_every_invalid_field_together()
    {
        CheckInError error = Error(new CheckIn.Unvalidated("abc", "x").Validate(Attendance(), null));

        CheckInError.Validation validation = Assert.IsType<CheckInError.Validation>(error);
        Assert.Equal(["InvalidReservationId", "InvalidStudentId"], validation.Errors.Select(e => e.Code));
    }

    [Fact]
    public void Validate_rejects_a_reservation_without_expected_attendance() =>
        Assert.IsType<CheckInError.UnknownReservation>(
            Error(new CheckIn.Unvalidated(ReservationIdText, Owner).Validate(null, null)));

    [Fact]
    public void Validate_rejects_another_student() =>
        Assert.IsType<CheckInError.NotYourReservation>(
            Error(new CheckIn.Unvalidated(ReservationIdText, "LM54321").Validate(Attendance(), null)));

    [Fact]
    public void Validate_rejects_a_second_check_in()
    {
        DateTimeOffset earlier = StartsAt.AddMinutes(-2);

        CheckInError.AlreadyCheckedIn error = Assert.IsType<CheckInError.AlreadyCheckedIn>(
            Error(new CheckIn.Unvalidated(ReservationIdText, Owner).Validate(Attendance(), earlier)));

        Assert.Equal(earlier, error.CheckedInAt);
    }

    [Fact]
    public void Validate_accepts_the_owner_of_a_confirmed_reservation() =>
        Assert.Equal(Attendance(), Ok(new CheckIn.Unvalidated(ReservationIdText, Owner).Validate(Attendance(), null)).Attendance);
}
