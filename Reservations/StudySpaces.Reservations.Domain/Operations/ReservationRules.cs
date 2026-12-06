using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Operations;



public static class ReservationRules
{
    extension(ReservationRequest.Validated request)
    {
        public Result<ReservationRequest.Checked, IReadOnlyList<RuleViolation>> CheckRules(
            IReadOnlyList<ActiveReservation> activeReservations,
            ReservationPolicy policy)
        {
            IReadOnlyList<RuleViolation> violations =
            [
                .. new RuleViolation?[]
                {
                    CheckDailyLimit(request, activeReservations, policy),
                    CheckCapacity(request),
                    CheckGroupMinimum(request, policy),
                    CheckEquipment(request),
                }.OfType<RuleViolation>(),
            ];

            return violations.Count == 0
                ? Result.Ok<ReservationRequest.Checked, IReadOnlyList<RuleViolation>>(
                    new ReservationRequest.Checked(request.StudentId, request.Space, request.TimeSlot, request.Participants))
                : Result.Error<ReservationRequest.Checked, IReadOnlyList<RuleViolation>>(violations);
        }
    }


    private static RuleViolation.DailyLimitExceeded? CheckDailyLimit(
        ReservationRequest.Validated request,
        IReadOnlyList<ActiveReservation> activeReservations,
        ReservationPolicy policy)
    {
        SpaceType type = request.Space.Type;

        Duration alreadyReserved = activeReservations
            .Where(existing => existing.StudentId == request.StudentId
                               && existing.SpaceType == type
                               && existing.TimeSlot.Date == request.TimeSlot.Date)
            .Aggregate(Duration.Zero, (total, existing) => total.Add(existing.TimeSlot.Duration));

        Duration requested = request.TimeSlot.Duration;
        Duration limit = policy.DailyLimitFor(type);

        return alreadyReserved.Add(requested).IsLongerThan(limit)
            ? new RuleViolation.DailyLimitExceeded(type, alreadyReserved, requested, limit)
            : null;
    }


    private static RuleViolation.CapacityExceeded? CheckCapacity(ReservationRequest.Validated request)
    {
        return request.Space.CanHost(request.Participants)
            ? null
            : new RuleViolation.CapacityExceeded(request.Participants, request.Space.Capacity);
    }


    private static RuleViolation.TooFewParticipants? CheckGroupMinimum(ReservationRequest.Validated request, ReservationPolicy policy)
    {
        return request.Space.Type == SpaceType.Group && request.Participants.Value < policy.MinGroupParticipants
            ? new RuleViolation.TooFewParticipants(request.Participants, policy.MinGroupParticipants)
            : null;
    }


    private static RuleViolation.MissingEquipment? CheckEquipment(ReservationRequest.Validated request)
    {
        IReadOnlyList<Equipment> missing = request.Space.MissingEquipment(request.RequiredEquipment);

        return missing.Count == 0
            ? null
            : new RuleViolation.MissingEquipment(missing);
    }
}
