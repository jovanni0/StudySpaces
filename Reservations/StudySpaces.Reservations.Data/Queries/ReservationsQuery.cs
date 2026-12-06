using Microsoft.EntityFrameworkCore;
using StudySpaces.Reservations.Data.Entities;

namespace StudySpaces.Reservations.Data.Queries;



public sealed class ReservationsQuery(ReservationsContext db) : IReservationsQuery
{
    public Task<ReservationRow?> GetByIdAsync(Guid reservationId, CancellationToken cancellationToken) =>
        ToRows(db.Reservations.Where(reservation => reservation.ReservationId == reservationId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ReservationRow>> GetByStudentAsync(string studentId, CancellationToken cancellationToken) =>
        await ToRows(db.Reservations
                .Where(reservation => reservation.StudentId == studentId)
                .OrderByDescending(reservation => reservation.StartsAt))
            .ToListAsync(cancellationToken);


    public async Task<IReadOnlyList<AvailableSpaceRow>> GetAvailableSpacesAsync(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int? participants,
        IReadOnlyList<string> equipment,
        CancellationToken cancellationToken)
    {
        IQueryable<SpaceEntity> spaces = db.Spaces.AsNoTracking();

        if (participants is int count)
        {
            spaces = spaces.Where(space => space.Capacity >= count);
        }

        // Fiecare dotare cerută adaugă o condiție: sala trebuie să le aibă pe toate.
        foreach (string item in equipment)
        {
            spaces = spaces.Where(space => space.Equipment.Any(e => e.Equipment == item));
        }

        // Aceeași condiție de suprapunere ca în TimeSlot.Overlaps și în ReservationsRepository.TryAddAsync.
        spaces = spaces.Where(space => !db.Reservations.Any(reservation =>
            reservation.SpaceId == space.SpaceId
            && reservation.Status != ReservationStatusColumn.Cancelled
            && reservation.StartsAt < endsAt
            && startsAt < reservation.EndsAt));

        return await spaces
            .OrderBy(space => space.SpaceId)
            .Select(space => new AvailableSpaceRow(
                space.SpaceId,
                space.Name,
                space.Type,
                space.Capacity,
                space.Equipment.Select(e => e.Equipment).ToList()))
            .ToListAsync(cancellationToken);
    }


    private IQueryable<ReservationRow> Rows() =>
        db.Reservations
            .AsNoTracking()
            .Select(reservation => new ReservationRow(
                reservation.ReservationId,
                reservation.StudentId,
                reservation.SpaceId,
                reservation.Space.Name,
                reservation.StartsAt,
                reservation.EndsAt,
                reservation.Participants,
                reservation.Status,
                reservation.CreatedAt));


    private static IQueryable<ReservationRow> ToRows(IQueryable<ReservationEntity> reservations) =>
        reservations
            .AsNoTracking()
            .Select(reservation => new ReservationRow(
                reservation.ReservationId,
                reservation.StudentId,
                reservation.SpaceId,
                reservation.Space.Name,
                reservation.StartsAt,
                reservation.EndsAt,
                reservation.Participants,
                reservation.Status,
                reservation.CreatedAt));
}
