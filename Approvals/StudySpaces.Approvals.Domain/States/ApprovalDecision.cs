using System.Diagnostics;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.States;


public abstract record ApprovalDecision
{
    private ApprovalDecision()
    { }


    public sealed record Approved(ApprovalRequest.Validated Request, ApprovedBy ApprovedBy) : ApprovalDecision;
    public sealed record AwaitingApproval(ApprovalRequest.Validated Request) : ApprovalDecision;


    public TResult Match<TResult>(
        Func<Approved, TResult> approved,
        Func<AwaitingApproval, TResult> awaitingApproval) => this switch
    {
        Approved e => approved(e),
        AwaitingApproval e => awaitingApproval(e),
        _ => throw new UnreachableException(),
    };
}
