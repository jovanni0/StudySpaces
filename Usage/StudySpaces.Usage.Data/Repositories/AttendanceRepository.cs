using Microsoft.EntityFrameworkCore;
using StudySpaces.Functional;
using StudySpaces.Usage.Data.Entities;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.Repositories;
using StudySpaces.Usage.Domain.States;
using StudySpaces.Usage.Domain.ValueObjects;

namespace StudySpaces.Usage.Data.Repositories;



public sealed class AttendanceRepository(UsageContext db) : IAttendanceRepository
{
    public async Task<ExpectedAttendance?> FindExpectedAsync(ReservationId reservationId, CancellationToken cancellationToken)
    {
        ExpectedAttendanceEntity? row = await db.ExpectedAttendances
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.ReservationId == reservationId.Value, cancellationToken);

        return row is null ? null : ToDomain(row);
    }


    public Task<DateTimeOffset?> FindCheckInAsync(ReservationId reservationId, CancellationToken cancellationToken) =>
        db.CheckIns
            .Where(c => c.ReservationId == reservationId.Value)
            .Select(c => (DateTimeOffset?)c.CheckedInAt)
            .SingleOrDefaultAsync(cancellationToken);


    public async Task<bool> AddExpectedAsync(ExpectedAttendance attendance, CancellationToken cancellationToken)
    {
        Guid id = attendance.ReservationId.Value;
        if (await db.ExpectedAttendances.AnyAsync(e => e.ReservationId == id, cancellationToken))
        {
            return false;
        }

        db.ExpectedAttendances.Add(new ExpectedAttendanceEntity
        {
            ReservationId = id,
            StudentId = attendance.StudentId.Value,
            SpaceId = attendance.SpaceId.Value,
            StartsAt = attendance.TimeSlot.StartsAt,
            EndsAt = attendance.TimeSlot.EndsAt,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            if (await db.ExpectedAttendances.AsNoTracking().AnyAsync(e => e.ReservationId == id, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }


    public async Task<Result<Unit, CheckInError.AlreadyCheckedIn>> TryRecordAsync(CheckIn.Recorded checkIn, CancellationToken cancellationToken)
    {
        db.CheckIns.Add(new CheckInEntity
        {
            ReservationId = checkIn.Attendance.ReservationId.Value,
            StudentId = checkIn.Attendance.StudentId.Value,
            CheckedInAt = checkIn.CheckedInAt,
            MinutesLate = checkIn.MinutesLate.Value,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
        catch (DbUpdateException)
        {
            if (await FindCheckInAsync(checkIn.Attendance.ReservationId, cancellationToken) is DateTimeOffset existing)
            {
                return new CheckInError.AlreadyCheckedIn(checkIn.Attendance.ReservationId, existing);
            }

            throw;
        }
    }


    private static ExpectedAttendance ToDomain(ExpectedAttendanceEntity row) => new(
        ReservationId.Create(row.ReservationId).GetValueOrThrow(_ => Corrupt("ReservationId", row.ReservationId.ToString())),
        StudentId.Create(row.StudentId).GetValueOrThrow(_ => Corrupt("StudentId", row.StudentId)),
        SpaceId.Create(row.SpaceId).GetValueOrThrow(_ => Corrupt("SpaceId", row.SpaceId)),
        TimeSlot.Create(row.StartsAt, row.EndsAt).GetValueOrThrow(_ => Corrupt("TimeSlot", $"{row.StartsAt}–{row.EndsAt}")));


    private static InvalidDataException Corrupt(string what, string value) =>
        new($"Valoare invalidă în baza de date pentru {what}: '{value}'.");
}
