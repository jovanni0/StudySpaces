using Microsoft.EntityFrameworkCore;

namespace StudySpaces.Usage.Data.Queries;



// Lista prezențelor unui student
public sealed class AttendanceQuery(UsageContext db)
{
    public async Task<IReadOnlyList<AttendanceRow>> GetByStudentAsync(string studentId, CancellationToken cancellationToken) =>
        await db.ExpectedAttendances
            .AsNoTracking()
            .Where(expected => expected.StudentId == studentId)
            .OrderByDescending(expected => expected.StartsAt)
            .Select(expected => new
            {
                Expected = expected,
                CheckIn = db.CheckIns.FirstOrDefault(c => c.ReservationId == expected.ReservationId),
            })
            .Select(row => new AttendanceRow(
                row.Expected.ReservationId,
                row.Expected.StudentId,
                row.Expected.SpaceId,
                row.Expected.StartsAt,
                row.Expected.EndsAt,
                row.CheckIn == null ? null : row.CheckIn.CheckedInAt,
                row.CheckIn == null ? null : row.CheckIn.MinutesLate))
            .ToListAsync(cancellationToken);
}
