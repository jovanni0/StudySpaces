using System.Diagnostics;
using StudySpaces.Contracts.Events;
using StudySpaces.Reservations.Domain.Events;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Mapping;



public static class ReservationCreatedMapping
{
    extension(ReservationCreated created)
    {
        public ReservationCreatedEvent ToIntegrationEvent() => new(
            created.Id.ToString(),
            created.StudentId.Value,
            created.SpaceId.Value,
            ToWire(created.SpaceType),
            created.TimeSlot.StartsAt,
            created.TimeSlot.EndsAt,
            created.Participants.Value,
            created.CreatedAt);
    }


    private static string ToWire(SpaceType type) => type switch
    {
        SpaceType.Individual => "Individual",
        SpaceType.Group => "Group",
        _ => throw new UnreachableException(),
    };
}
