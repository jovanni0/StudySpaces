using StudySpaces.Usage.Domain.Events;
using StudySpaces.Usage.Domain.States;

namespace StudySpaces.Usage.Domain.Operations;



// Pasul 3: Timely -> Recorded
public static class CheckInRecording
{
    extension(CheckIn.Timely checkIn)
    {
        public CheckIn.Recorded Record(DateTimeOffset now) => new(checkIn.Attendance, checkIn.MinutesLate, now);
    }


    extension(CheckIn.Recorded checkIn)
    {
        public CheckedIn ToEvent() => new(
            checkIn.Attendance.ReservationId,
            checkIn.Attendance.StudentId,
            checkIn.Attendance.SpaceId,
            checkIn.Attendance.TimeSlot,
            checkIn.CheckedInAt,
            checkIn.MinutesLate);
    }
}
