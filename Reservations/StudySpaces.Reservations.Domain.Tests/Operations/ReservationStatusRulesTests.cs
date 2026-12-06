using StudySpaces.Reservations.Domain.Operations;
using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;

namespace StudySpaces.Reservations.Domain.Tests.Operations;



public sealed class ReservationStatusRulesTests
{
    [Theory]
    [InlineData(ReservationStatus.Requested, ReservationStatus.PendingApproval)]
    [InlineData(ReservationStatus.Requested, ReservationStatus.Confirmed)] // interval scurt, confirmare directă
    [InlineData(ReservationStatus.PendingApproval, ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Confirmed, ReservationStatus.Used)]
    public void The_happy_path_moves_forward(ReservationStatus from, ReservationStatus to)
    {
        Assert.True(ReservationStatusRules.CanAdvance(from, to));
    }

    [Theory]
    [InlineData(ReservationStatus.Confirmed, ReservationStatus.PendingApproval)] // ApprovalRequested sosit după Confirmed
    [InlineData(ReservationStatus.Confirmed, ReservationStatus.Confirmed)]       // ReservationConfirmed livrat de două ori
    [InlineData(ReservationStatus.Used, ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Requested, ReservationStatus.Used)]           // check-in fără confirmare
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Confirmed)]
    public void Duplicates_late_messages_and_skipped_steps_are_rejected(ReservationStatus from, ReservationStatus to)
    {
        Assert.False(ReservationStatusRules.CanAdvance(from, to));
    }
}
