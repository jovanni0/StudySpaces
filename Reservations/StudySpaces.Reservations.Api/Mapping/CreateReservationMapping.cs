using System.Globalization;
using StudySpaces.Reservations.Api.Models;
using StudySpaces.Reservations.Data.Entities;
using StudySpaces.Reservations.Domain.Commands;
using StudySpaces.Reservations.Domain.Events;

namespace StudySpaces.Reservations.Api.Mapping;



public static class CreateReservationMapping
{
    extension(CreateReservationRequest request)
    {
        public CreateReservationCommand ToCommand() => new(
            request.StudentId,
            request.SpaceId,
            request.StartsAt,
            request.EndsAt,
            request.Participants?.ToString(CultureInfo.InvariantCulture),
            request.RequiredEquipment ?? []);
    }


    extension(ReservationCreated created)
    {
        public ReservationResponse ToResponse() => new(
            created.Id.Value,
            created.StudentId.Value,
            created.SpaceId.Value,
            created.TimeSlot.StartsAt,
            created.TimeSlot.EndsAt,
            created.Participants.Value,
            ReservationStatusColumn.Requested,
            created.CreatedAt);
    }
}
