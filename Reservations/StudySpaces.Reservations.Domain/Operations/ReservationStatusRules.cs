using System.Diagnostics;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Operations;



public static class ReservationStatusRules
{
    public static IReadOnlyList<ReservationStatus> AllowedPredecessors(ReservationStatus target) => target switch
    {
        ReservationStatus.Requested => [],
        ReservationStatus.PendingApproval => [ReservationStatus.Requested],
        ReservationStatus.Confirmed => [ReservationStatus.Requested, ReservationStatus.PendingApproval],
        ReservationStatus.Used => [ReservationStatus.Confirmed],
        ReservationStatus.Cancelled => [ReservationStatus.Requested, ReservationStatus.PendingApproval, ReservationStatus.Confirmed],
        _ => throw new UnreachableException(),
    };

    public static bool CanAdvance(ReservationStatus from, ReservationStatus to) =>
        AllowedPredecessors(to).Contains(from);
}
