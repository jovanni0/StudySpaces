using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;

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
}
