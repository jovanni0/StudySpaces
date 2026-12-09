using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Approvals.Api.Mapping;
using StudySpaces.Approvals.Api.Models;
using StudySpaces.Approvals.Domain.Commands;
using StudySpaces.Approvals.Domain.Repositories;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.Workflows;
using StudySpaces.Contracts;
using StudySpaces.Events;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Api.Endpoints;


public static class ApprovalsEndpoints
{
    public static IEndpointRouteBuilder MapApprovals(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/approvals").WithTags("Approvals");

        group.MapGet("/pending", GetPendingAsync)
            .WithName("GetPendingApprovals")
            .WithSummary("Cererile care așteaptă aprobarea bibliotecarului.");

        group.MapPost("/{reservationId:guid}/approve", ApproveAsync)
            .WithName("ApproveReservation")
            .WithSummary("Aprobă o rezervare în așteptare.");

        return app;
    }


    private static async Task<Ok<IReadOnlyList<ApprovalResponse>>> GetPendingAsync(
        IApprovalRequestsRepository repository,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ApprovalRequest.Pending> requests = await repository.GetPendingAsync(cancellationToken);
        return TypedResults.Ok<IReadOnlyList<ApprovalResponse>>([.. requests.Select(request => request.ToResponse())]);
    }


    private static async Task<Results<Ok<ApprovalResponse>, ValidationProblem, ProblemHttpResult>> ApproveAsync(
        Guid reservationId,
        ApproveReservationRequest request,
        ConfirmReservationWorkflow workflow,
        IEventSender events,
        CancellationToken cancellationToken)
    {
        Result<ApprovalRequest, Domain.Errors.ConfirmReservationError> result = await workflow.ExecuteAsync(
            new ConfirmReservationCommand(
                reservationId.ToString(),
                null,
                null,
                null,
                null,
                null,
                request.LibrarianId),
            cancellationToken);

        return await result.Match<Task<Results<Ok<ApprovalResponse>, ValidationProblem, ProblemHttpResult>>>(
            async approval =>
            {
                switch (approval)
                {
                    case ApprovalRequest.Approved approved:
                        await events.SendAsync(Topics.Approvals, approved.ToIntegrationEvent(), cancellationToken);
                        break;
                    case ApprovalRequest.Pending pending:
                        await events.SendAsync(Topics.Approvals, pending.ToIntegrationEvent(), cancellationToken);
                        break;
                    default:
                        throw new InvalidOperationException($"Unexpected approval state {approval.GetType().Name}.");
                }

                return TypedResults.Ok(approval.ToResponse());
            },
            error => Task.FromResult(error.ToHttpResult()));
    }
}
