using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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


    public async Task<Result<Unit, CreateReservationError.SlotUnavailable>> TryAddAsync(
        ReservationRequest.Created reservation,
        CancellationToken cancellationToken)
    {
        string spaceId = reservation.Space.Id.Value;
        DateTimeOffset startsAt = reservation.TimeSlot.StartsAt;
        DateTimeOffset endsAt = reservation.TimeSlot.EndsAt;

        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Blochează rândul sălii până la sfârșitul tranzacției: o altă salvare pentru aceeași sală așteaptă aici,
        // deci verificarea de mai jos vede garantat și rezervările salvate între timp.
        await db.Database.ExecuteSqlAsync(
            $"SELECT SpaceId FROM reservations.Space WITH (UPDLOCK, ROWLOCK) WHERE SpaceId = {spaceId}",
            cancellationToken);

        List<Guid> conflicts = await db.Reservations
            .Where(existing => existing.SpaceId == spaceId
                               && existing.Status != ReservationStatus.Cancelled
                               && existing.StartsAt < endsAt
                               && startsAt < existing.EndsAt)
            .Select(existing => existing.ReservationId)
            .ToListAsync(cancellationToken);

        if (conflicts.Count > 0)
        {
            // Fără CommitAsync: la ieșirea din metodă, "await using" eliberează tranzacția, care face rollback.
            return new CreateReservationError.SlotUnavailable(
                reservation.Space.Id, reservation.TimeSlot, [.. conflicts.Select(EntityMapping.ToReservationId)]);
        }

        db.Reservations.Add(ToEntity(reservation));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }


    private static ActiveReservation ToActiveReservation(ActiveReservationRow row) => new(
        EntityMapping.ToReservationId(row.ReservationId),
        EntityMapping.ToStudentId(row.StudentId),
        EntityMapping.ToSpaceId(row.SpaceId),
        EntityMapping.ToSpaceType(row.SpaceType),
        EntityMapping.ToTimeSlot(row.StartsAt, row.EndsAt));


    private static ReservationEntity ToEntity(ReservationRequest.Created reservation) => new()
    {
        ReservationId = reservation.Id.Value,
        StudentId = reservation.StudentId.Value,
        SpaceId = reservation.Space.Id.Value,
        StartsAt = reservation.TimeSlot.StartsAt,
        EndsAt = reservation.TimeSlot.EndsAt,
        Participants = reservation.Participants.Value,
        Status = ReservationStatus.Requested,
        CreatedAt = reservation.CreatedAt,
    };


    private sealed record ActiveReservationRow(
        Guid ReservationId,
        string StudentId,
        string SpaceId,
        string SpaceType,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt
    );
}
