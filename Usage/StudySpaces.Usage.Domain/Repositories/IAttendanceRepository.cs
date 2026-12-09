using StudySpaces.Functional;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.States;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Repositories;



// Accesul la datele de prezență
public interface IAttendanceRepository
{
    Task<ExpectedAttendance?> FindExpectedAsync(ReservationId reservationId, CancellationToken cancellationToken);

    Task<DateTimeOffset?> FindCheckInAsync(ReservationId reservationId, CancellationToken cancellationToken);

    Task<bool> AddExpectedAsync(ExpectedAttendance attendance, CancellationToken cancellationToken);

    Task<Result<Unit, CheckInError.AlreadyCheckedIn>> TryRecordAsync(CheckIn.Recorded checkIn, CancellationToken cancellationToken);
}
