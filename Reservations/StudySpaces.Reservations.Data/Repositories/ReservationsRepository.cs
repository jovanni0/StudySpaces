using Microsoft.EntityFrameworkCore;
using StudySpaces.Functional;
using StudySpaces.Reservations.Data.Entities;
using StudySpaces.Reservations.Data.Mapping;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.States;

namespace StudySpaces.Reservations.Data.Repositories;



public sealed class ReservationsRepository(ReservationsContext db) : IReservationsRepository
{
    public async Task<IReadOnlyList<ActiveReservation>> GetActiveAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken
    )
    {
        List<ActiveReservationRow> rows = await db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.Status != ReservationStatus.Cancelled
                                  && reservation.StartsAt >= from
                                  && reservation.StartsAt < to)
            .Select(reservation => new ActiveReservationRow(
                reservation.ReservationId,
                reservation.StudentId,
                reservation.SpaceId,
                reservation.Space.Type,
                reservation.StartsAt,
                reservation.EndsAt))
            .ToListAsync(cancellationToken);

        return [.. rows.Select(ToActiveReservation)];
    }


    public Task<Result<Unit, CreateReservationError.SlotUnavailable>> TryAddAsync(
        ReservationRequest.Created reservation,
        CancellationToken cancellationToken
    ) =>
        throw new NotImplementedException("Salvarea vine la pasul 18.");


    private static ActiveReservation ToActiveReservation(ActiveReservationRow row) => new(
        EntityMapping.ToReservationId(row.ReservationId),
        EntityMapping.ToStudentId(row.StudentId),
        EntityMapping.ToSpaceId(row.SpaceId),
        EntityMapping.ToSpaceType(row.SpaceType),
        EntityMapping.ToTimeSlot(row.StartsAt, row.EndsAt));


    private sealed record ActiveReservationRow(
        Guid ReservationId,
        string StudentId,
        string SpaceId,
        string SpaceType,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt
    );
}
