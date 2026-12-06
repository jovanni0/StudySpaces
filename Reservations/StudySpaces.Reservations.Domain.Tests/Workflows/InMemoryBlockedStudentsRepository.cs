using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Tests.Workflows;



internal sealed class InMemoryBlockedStudentsRepository(IReadOnlyDictionary<StudentId, DateTimeOffset> blocks)
    : IBlockedStudentsRepository
{
    public InMemoryBlockedStudentsRepository()
        : this(new Dictionary<StudentId, DateTimeOffset>())
    {
    }

    public Task<IReadOnlyDictionary<StudentId, DateTimeOffset>> GetActiveBlocksAsync(
        DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult(blocks);
}
