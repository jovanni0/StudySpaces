using StudySpaces.Functional;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.Repositories;
using StudySpaces.Usage.Domain.States;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Tests.Workflows;



// Repository în memorie pentru teste
internal sealed class InMemoryAttendanceRepository(bool loseTheRaceOnSave = false) : IAttendanceRepository
{
    private readonly Dictionary<ReservationId, ExpectedAttendance> expected = [];

    public Dictionary<ReservationId, CheckIn.Recorded> CheckIns { get; } = [];


    public Task<ExpectedAttendance?> FindExpectedAsync(ReservationId reservationId, CancellationToken cancellationToken) =>
        Task.FromResult(expected.GetValueOrDefault(reservationId));

    public Task<DateTimeOffset?> FindCheckInAsync(ReservationId reservationId, CancellationToken cancellationToken) =>
        Task.FromResult(CheckIns.TryGetValue(reservationId, out CheckIn.Recorded? checkIn) ? checkIn.CheckedInAt : (DateTimeOffset?)null);

    public Task<bool> AddExpectedAsync(ExpectedAttendance attendance, CancellationToken cancellationToken) =>
        Task.FromResult(expected.TryAdd(attendance.ReservationId, attendance));

    public Task<Result<Unit, CheckInError.AlreadyCheckedIn>> TryRecordAsync(CheckIn.Recorded checkIn, CancellationToken cancellationToken)
    {
        if (loseTheRaceOnSave)
        {
            return Task.FromResult(Result.Error<Unit, CheckInError.AlreadyCheckedIn>(
                new CheckInError.AlreadyCheckedIn(checkIn.Attendance.ReservationId, checkIn.CheckedInAt)));
        }

        CheckIns.Add(checkIn.Attendance.ReservationId, checkIn);
        return Task.FromResult(Result.Ok<Unit, CheckInError.AlreadyCheckedIn>(Unit.Value));
    }
}
