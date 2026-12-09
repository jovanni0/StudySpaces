using System.Diagnostics;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.States;


public abstract record ApprovalRequest
{
    private ApprovalRequest()
    { }


    public sealed record Unvalidated(
        string? ReservationId,
        string? StudentId,
        string? SpaceId,
        string? SpaceType,
        string? StartsAt,
        string? EndsAt,
        string? LibrarianId) : ApprovalRequest;

    public sealed record Validated(
        ReservationId ReservationId,
        StudentId StudentId,
        SpaceId SpaceId,
        SpaceType SpaceType,
        TimeSlot TimeSlot,
        Duration Duration,
        LibrarianId? ManualApproval) : ApprovalRequest;

    public sealed record Pending(
        ReservationId ReservationId,
        StudentId StudentId,
        SpaceId SpaceId,
        SpaceType SpaceType,
        TimeSlot TimeSlot,
        Duration Duration,
        DateTimeOffset RequestedAt) : ApprovalRequest;

    public sealed record Approved(
        ReservationId ReservationId,
        StudentId StudentId,
        SpaceId SpaceId,
        SpaceType SpaceType,
        TimeSlot TimeSlot,
        Duration Duration,
        ApprovedBy ApprovedBy,
        DateTimeOffset ConfirmedAt,
        DateTimeOffset ReminderAt) : ApprovalRequest;


    public TResult Match<TResult>(
        Func<Unvalidated, TResult> unvalidated,
        Func<Validated, TResult> validated,
        Func<Pending, TResult> pending,
        Func<Approved, TResult> approved) => this switch
    {
        Unvalidated e => unvalidated(e),
        Validated e => validated(e),
        Pending e => pending(e),
        Approved e => approved(e),
        _ => throw new UnreachableException(),
    };
}
