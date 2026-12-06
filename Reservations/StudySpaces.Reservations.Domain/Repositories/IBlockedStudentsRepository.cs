using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Repositories;



public interface IBlockedStudentsRepository
{
    Task<IReadOnlyDictionary<StudentId, DateTimeOffset>> GetActiveBlocksAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
