using StudySpaces.Functional;
using StudySpaces.Usage.Domain.Commands;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.Events;
using StudySpaces.Usage.Domain.Operations;
using StudySpaces.Usage.Domain.Policies;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.Repositories;
using StudySpaces.Usage.Domain.States;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Domain.Workflows;



// Workflow-ul de check-in: impur -> pur -> impur
public sealed class CheckInWorkflow(
    IAttendanceRepository attendanceRepository,
    CheckInWindow checkInWindow,
    TimeProvider timeProvider
)
{
    public async Task<Result<CheckedIn, CheckInError>> ExecuteAsync(CheckInCommand command, CancellationToken cancellationToken)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();

        // 1. Impur: încarcă datele
        ExpectedAttendance? expected = null;
        DateTimeOffset? existingCheckIn = null;

        if (ReservationId.Parse(command.ReservationId) is Result<ReservationId, InvalidReservationId>.Ok id)
        {
            expected = await attendanceRepository.FindExpectedAsync(id.Value, cancellationToken);
            existingCheckIn = await attendanceRepository.FindCheckInAsync(id.Value, cancellationToken);
        }

        // 2. Pur: decide
        Result<CheckIn.Recorded, CheckInError> recorded = Run(command, expected, existingCheckIn, checkInWindow, now);

        // 3. Impur: salvează și produce evenimentul
        return await Task.FromResult(recorded)
            .Bind(checkIn => SaveAsync(checkIn, cancellationToken))
            .Map(checkIn => checkIn.ToEvent());
    }


    // Nucleul pur
    public static Result<CheckIn.Recorded, CheckInError> Run(
        CheckInCommand command,
        ExpectedAttendance? expected,
        DateTimeOffset? existingCheckIn,
        CheckInWindow window,
        DateTimeOffset now) =>
        new CheckIn.Unvalidated(command.ReservationId, command.StudentId)
            .Validate(expected, existingCheckIn)
            .Bind(validated => validated.CheckWindow(window, now))
            .Map(timely => timely.Record(now));


    private async Task<Result<CheckIn.Recorded, CheckInError>> SaveAsync(
        CheckIn.Recorded checkIn, CancellationToken cancellationToken) =>
        (await attendanceRepository.TryRecordAsync(checkIn, cancellationToken))
        .Map(_ => checkIn)
        .MapError(error => (CheckInError)error);
}
