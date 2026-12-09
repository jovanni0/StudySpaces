using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Functional;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.Repositories;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Api.Messaging;



// Salvează prezența așteptată la ReservationConfirmed
internal sealed partial class ReservationConfirmedHandler(
    IAttendanceRepository attendance,
    ILogger<ReservationConfirmedHandler> logger) : IEventHandler<ReservationConfirmedEvent>
{
    public async Task<EventProcessingResult> HandleAsync(ReservationConfirmedEvent @event, CancellationToken cancellationToken)
    {
        if (ToExpectedAttendance(@event) is not Result<ExpectedAttendance, string>.Ok ok)
        {
            LogInvalid(logger, @event.ReservationId);
            return EventProcessingResult.Failed;
        }

        bool added = await attendance.AddExpectedAsync(ok.Value, cancellationToken);
        LogSaved(logger, @event.ReservationId, added ? "saved" : "duplicate, ignored");
        return EventProcessingResult.Completed;
    }


    private static Result<ExpectedAttendance, string> ToExpectedAttendance(ReservationConfirmedEvent @event) =>
        ReservationId.Parse(@event.ReservationId).MapError(e => $"reservation id {e.Raw}")
            .Bind(reservationId => StudentId.Create(@event.StudentId).MapError(e => $"student id {e.Raw}")
            .Bind(studentId => SpaceId.Create(@event.SpaceId).MapError(e => $"space id {e.Raw}")
            .Bind(spaceId => TimeSlot.Create(@event.StartsAt, @event.EndsAt).MapError(_ => "time slot")
            .Map(slot => new ExpectedAttendance(reservationId, studentId, spaceId, slot)))));


    [LoggerMessage(Level = LogLevel.Warning, Message = "ReservationConfirmed with invalid data for reservation {ReservationId}")]
    private static partial void LogInvalid(ILogger logger, string? reservationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Expected attendance for reservation {ReservationId}: {Outcome}")]
    private static partial void LogSaved(ILogger logger, string reservationId, string outcome);
}
