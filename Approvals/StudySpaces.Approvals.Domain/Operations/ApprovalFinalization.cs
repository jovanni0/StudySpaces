using StudySpaces.Approvals.Domain.Policies;
using StudySpaces.Approvals.Domain.States;

namespace StudySpaces.Approvals.Domain.Operations;


public static class ApprovalFinalization
{
    extension(ApprovalDecision decision)
    {
        public ApprovalRequest Finalize(ApprovalPolicy policy, DateTimeOffset now) =>
            decision.Match<ApprovalRequest>(
                approved => new ApprovalRequest.Approved(
                    approved.Request.ReservationId,
                    approved.Request.StudentId,
                    approved.Request.SpaceId,
                    approved.Request.SpaceType,
                    approved.Request.TimeSlot,
                    approved.Request.Duration,
                    approved.ApprovedBy,
                    now,
                    approved.Request.TimeSlot.StartsAt - policy.ReminderLead),
                awaiting => new ApprovalRequest.Pending(
                    awaiting.Request.ReservationId,
                    awaiting.Request.StudentId,
                    awaiting.Request.SpaceId,
                    awaiting.Request.SpaceType,
                    awaiting.Request.TimeSlot,
                    awaiting.Request.Duration,
                    now));
    }
}
