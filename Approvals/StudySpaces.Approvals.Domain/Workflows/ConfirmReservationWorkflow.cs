using StudySpaces.Approvals.Domain.Commands;
using StudySpaces.Approvals.Domain.Errors;
using StudySpaces.Approvals.Domain.Operations;
using StudySpaces.Approvals.Domain.Policies;
using StudySpaces.Approvals.Domain.Repositories;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.Workflows;


public sealed class ConfirmReservationWorkflow(
    IApprovalRequestsRepository repository,
    ApprovalPolicy policy,
    IReadOnlySet<LibrarianId> knownLibrarians,
    TimeProvider timeProvider)
{
    public async Task<Result<ApprovalRequest, ConfirmReservationError>> ExecuteAsync(
        ConfirmReservationCommand command,
        CancellationToken cancellationToken)
    {
        ApprovalRequest? existing = null;
        Result<ReservationId, InvalidReservationId> reservationId = ReservationId.Parse(command.ReservationId);
        if (reservationId is Result<ReservationId, InvalidReservationId>.Ok parsedId)
        {
            existing = await repository.GetByReservationIdAsync(parsedId.Value, cancellationToken);
        }

        Result<ApprovalRequest, ConfirmReservationError> result = Confirm(
            command, existing, knownLibrarians, policy, timeProvider.GetUtcNow());

        if (result is Result<ApprovalRequest, ConfirmReservationError>.Error)
        {
            return result;
        }

        ApprovalRequest request = ((Result<ApprovalRequest, ConfirmReservationError>.Ok)result).Value;
        if (await repository.TrySaveAsync(request, cancellationToken))
        {
            return request;
        }

        ApprovalRequest? current = await repository.GetByReservationIdAsync(
            GetReservationId(request), cancellationToken);
        if (current is null)
        {
            throw new InvalidOperationException(
                $"Approval state for reservation {GetReservationId(request)} changed during save but could not be reloaded.");
        }

        return command.LibrarianId is null
            ? new ConfirmReservationError.AlreadyDecided(GetReservationId(request), StatusOf(current))
            : new ConfirmReservationError.NotPending(GetReservationId(request), StatusOf(current));
    }


    public static Result<ApprovalRequest, ConfirmReservationError> Confirm(
        ConfirmReservationCommand command,
        ApprovalRequest? existing,
        IReadOnlySet<LibrarianId> knownLibrarians,
        ApprovalPolicy policy,
        DateTimeOffset now) =>
        new ApprovalRequest.Unvalidated(
                command.ReservationId,
                command.StudentId,
                command.SpaceId,
                command.SpaceType,
                command.StartsAt,
                command.EndsAt,
                command.LibrarianId)
            .Validate(existing, knownLibrarians)
            .Map(validated => validated.Decide(policy))
            .Map(decision => decision.Finalize(policy, now));


    private static ReservationId GetReservationId(ApprovalRequest request) => request switch
    {
        ApprovalRequest.Pending pending => pending.ReservationId,
        ApprovalRequest.Approved approved => approved.ReservationId,
        _ => throw new InvalidOperationException($"Unexpected approval state {request.GetType().Name}."),
    };


    private static string StatusOf(ApprovalRequest request) => request switch
    {
        ApprovalRequest.Pending => "Pending",
        ApprovalRequest.Approved => "Approved",
        _ => "Decided",
    };
}
