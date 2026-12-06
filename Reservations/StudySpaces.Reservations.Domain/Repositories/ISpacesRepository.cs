using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Repositories;



public interface ISpacesRepository
{
    Task<IReadOnlyDictionary<SpaceId, Space>> GetCatalogAsync(CancellationToken cancellationToken);
}
