using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Tests.Workflows;



internal sealed class InMemorySpacesRepository(params Space[] spaces) : ISpacesRepository
{
    public Task<IReadOnlyDictionary<SpaceId, Space>> GetCatalogAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<SpaceId, Space>>(spaces.ToDictionary(space => space.Id));
}
