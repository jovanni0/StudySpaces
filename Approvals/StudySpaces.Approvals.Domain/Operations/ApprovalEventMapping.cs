using StudySpaces.Approvals.Domain.Events;
using StudySpaces.Approvals.Domain.States;

namespace StudySpaces.Approvals.Domain.Operations;


public static class ApprovalEventMapping
{
    extension(ApprovalRequest.Pending request)
    {
        public ApprovalRequested ToEvent() => new(
            request.ReservationId,
            request.StudentId,
            request.SpaceId,
            request.TimeSlot,
            request.Duration,
            request.RequestedAt);
    }


    extension(ApprovalRequest.Approved request)
    {
        public ReservationConfirmed ToEvent() => new(
            request.ReservationId,
            request.StudentId,
            request.SpaceId,
            request.TimeSlot,
            request.ApprovedBy,
            request.ConfirmedAt,
            request.ReminderAt);
    }
}
