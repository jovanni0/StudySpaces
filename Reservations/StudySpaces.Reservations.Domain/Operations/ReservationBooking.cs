using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;
using StudySpaces.Reservations.Domain.Events;

namespace StudySpaces.Reservations.Domain.Operations;



public static class ReservationBooking
{
    extension(ReservationRequest.Checked request)
    {
        public Result<ReservationRequest.Created, CreateReservationError.SlotUnavailable> Reserve(
            IReadOnlyList<ActiveReservation> activeReservations,
            ReservationId newReservationId,
            DateTimeOffset now)
        {
            List<ReservationId> conflicts =
            [
                .. activeReservations
                    .Where(existing => existing.SpaceId == request.Space.Id && existing.TimeSlot.Overlaps(request.TimeSlot))
                    .Select(existing => existing.Id),
            ];

            return conflicts.Count == 0
                ? new ReservationRequest.Created(newReservationId, request.StudentId, request.Space, request.TimeSlot, request.Participants, now)
                : new CreateReservationError.SlotUnavailable(request.Space.Id, request.TimeSlot, conflicts);
        }
    }


    extension(ReservationRequest.Created reservation)
    {
        public ReservationCreated ToEvent() => new(
            reservation.Id,
            reservation.StudentId,
            reservation.Space.Id,
            reservation.Space.Type,
            reservation.TimeSlot,
            reservation.Participants,
            reservation.CreatedAt);
    }
}
