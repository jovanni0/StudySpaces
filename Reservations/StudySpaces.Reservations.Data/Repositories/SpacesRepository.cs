using Microsoft.EntityFrameworkCore;
using StudySpaces.Reservations.Data.Entities;
using StudySpaces.Reservations.Data.Mapping;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Data.Repositories;



public sealed class SpacesRepository(ReservationsContext db) : ISpacesRepository
{
    public async Task<IReadOnlyDictionary<SpaceId, Space>> GetCatalogAsync(CancellationToken cancellationToken)
    {
        List<SpaceEntity> rows = await db.Spaces
            .AsNoTracking()
            .Include(space => space.Equipment)
            .ToListAsync(cancellationToken);

        return rows.Select(EntityMapping.ToSpace).ToDictionary(space => space.Id);
    }
}
