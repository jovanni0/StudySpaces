using StudySpaces.Events;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Messaging;



internal static partial class ReservationStatusUpdate
{
    public static Task<EventProcessingResult> ApplyAsync(
        IReservationsRepository reservations,
        string? rawReservationId,
        ReservationStatus target,
        ILogger logger,
        CancellationToken cancellationToken) =>
        ReservationId.Parse(rawReservationId).Match(
            id => AdvanceAsync(reservations, id, target, logger, cancellationToken),
            _ =>
            {
                // Un ID care nu e GUID nu va deveni valid la o nouă încercare: direct la mesaje moarte.
                LogInvalidId(logger, rawReservationId);
                return Task.FromResult(EventProcessingResult.Failed);
            });

    private static async Task<EventProcessingResult> AdvanceAsync(
        IReservationsRepository reservations,
        ReservationId id,
        ReservationStatus target,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        StatusUpdateOutcome outcome = await reservations.AdvanceStatusAsync(id, target, cancellationToken);
        LogOutcome(logger, id.Value, target, outcome);

        return outcome switch
        {
            // Duplicat sau mesaj întârziat: tratat cu succes, nu e nimic de reîncercat.
            StatusUpdateOutcome.Advanced or StatusUpdateOutcome.Ignored => EventProcessingResult.Completed,

            // Rezervarea se salvează ÎNAINTE de publicarea evenimentului, deci "nu există" nu e o problemă de
            // timing pe care o rezolvă o reîncercare; e un ID greșit trimis de alt context.
            _ => EventProcessingResult.Failed,
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Event carries an invalid reservation id: {RawReservationId}")]
    private static partial void LogInvalidId(ILogger logger, string? rawReservationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Reservation {ReservationId} → {Target}: {Outcome}")]
    private static partial void LogOutcome(ILogger logger, Guid reservationId, ReservationStatus target, StatusUpdateOutcome outcome);
}
