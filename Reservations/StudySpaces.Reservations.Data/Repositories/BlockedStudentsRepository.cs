using Microsoft.EntityFrameworkCore;
using StudySpaces.Reservations.Data.Entities;
using StudySpaces.Reservations.Data.Mapping;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Data.Repositories;



public sealed class BlockedStudentsRepository(ReservationsContext db) : IBlockedStudentsRepository
{
    public async Task<IReadOnlyDictionary<StudentId, DateTimeOffset>> GetActiveBlocksAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        List<BlockedStudentEntity> rows = await db.BlockedStudents
            .AsNoTracking()
            .Where(blocked => blocked.BlockedUntil > now)
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            blocked => EntityMapping.ToStudentId(blocked.StudentId),
            blocked => blocked.BlockedUntil);
    }
}
