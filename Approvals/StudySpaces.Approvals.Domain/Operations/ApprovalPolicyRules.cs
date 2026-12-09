using StudySpaces.Approvals.Domain.Policies;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Operations;


public static class ApprovalPolicyRules
{
    extension(ApprovalRequest.Validated request)
    {
        public ApprovalDecision Decide(ApprovalPolicy policy) =>
            request.ManualApproval is LibrarianId librarian
                ? new ApprovalDecision.Approved(request, new ApprovedBy.Librarian(librarian))
                : request.Duration.IsAtMost(policy.ApprovalThreshold)
                    ? new ApprovalDecision.Approved(request, new ApprovedBy.Automatic())
                    : new ApprovalDecision.AwaitingApproval(request);
    }
}
