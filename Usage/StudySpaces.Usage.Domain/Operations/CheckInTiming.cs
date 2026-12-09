using StudySpaces.Functional;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.Policies;
using StudySpaces.Usage.Domain.States;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Operations;



// Pasul 2: Validated -> Timely
public static class CheckInTiming
{
    extension(CheckIn.Validated checkIn)
    {
        public Result<CheckIn.Timely, CheckInError> CheckWindow(CheckInWindow window, DateTimeOffset now)
        {
            DateTimeOffset startsAt = checkIn.Attendance.TimeSlot.StartsAt;
            DateTimeOffset opensAt = window.OpensAt(startsAt);
            DateTimeOffset closesAt = window.ClosesAt(startsAt);

            if (now < opensAt)
            {
                return new CheckInError.TooEarly(checkIn.Attendance.ReservationId, opensAt);
            }

            if (now > closesAt)
            {
                return new CheckInError.TooLate(checkIn.Attendance.ReservationId, closesAt);
            }

            return new CheckIn.Timely(checkIn.Attendance, MinutesLate.Between(startsAt, now));
        }
    }
}
