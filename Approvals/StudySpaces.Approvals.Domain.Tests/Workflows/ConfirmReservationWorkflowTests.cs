using StudySpaces.Approvals.Domain.Commands;
using StudySpaces.Approvals.Domain.Errors;
using StudySpaces.Approvals.Domain.Policies;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Approvals.Domain.Workflows;
using StudySpaces.Functional;
using Xunit;

namespace StudySpaces.Approvals.Domain.Tests.Workflows;


public sealed class ConfirmReservationWorkflowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    private static readonly ApprovalPolicy Policy = new(Ok(Duration.Create(120)), TimeSpan.FromMinutes(30));
    private static readonly IReadOnlySet<LibrarianId> Librarians =
        new HashSet<LibrarianId> { Ok(LibrarianId.Create("B-01")) };


    [Fact]
    public void Confirm_short_reservation_automatically_approves_and_sets_reminder()
    {
        ApprovalRequest.Approved approved = Assert.IsType<ApprovalRequest.Approved>(Ok(
            ConfirmReservationWorkflow.Confirm(Command(endsAt: "2026-12-08T12:00:00+02:00"), null, Librarians, Policy, Now)));

        Assert.IsType<ApprovedBy.Automatic>(approved.ApprovedBy);
        Assert.Equal(Now, approved.ConfirmedAt);
        Assert.Equal(new DateTimeOffset(2026, 12, 8, 9, 30, 0, TimeSpan.FromHours(2)), approved.ReminderAt);
    }


    [Fact]
    public void Confirm_long_reservation_creates_pending_approval()
    {
        ApprovalRequest.Pending pending = Assert.IsType<ApprovalRequest.Pending>(Ok(
            ConfirmReservationWorkflow.Confirm(Command(endsAt: "2026-12-08T14:00:00+02:00"), null, Librarians, Policy, Now)));

        Assert.Equal(Now, pending.RequestedAt);
        Assert.Equal(240, pending.Duration.Minutes);
    }


    [Fact]
    public void Confirm_manual_approval_uses_persisted_pending_request()
    {
        ApprovalRequest.Pending existing = PendingRequest();

        ApprovalRequest.Approved approved = Assert.IsType<ApprovalRequest.Approved>(Ok(
            ConfirmReservationWorkflow.Confirm(
                new ConfirmReservationCommand(existing.ReservationId.ToString(), null, null, null, null, null, "B-01"),
                existing,
                Librarians,
                Policy,
                Now)));

        Assert.Equal(existing.StudentId, approved.StudentId);
        Assert.Equal(existing.TimeSlot, approved.TimeSlot);
        Assert.Equal(new ApprovedBy.Librarian(Ok(LibrarianId.Create("B-01"))), approved.ApprovedBy);
    }


    [Fact]
    public void Confirm_reports_all_independent_validation_errors()
    {
        ConfirmReservationError.Validation validation = Assert.IsType<ConfirmReservationError.Validation>(Error(
            ConfirmReservationWorkflow.Confirm(
                new ConfirmReservationCommand("bad", "x", "bad", "Other", "not a date", "also not a date", null),
                null,
                Librarians,
                Policy,
                Now)));

        Assert.Equal(5, validation.Errors.Count);
    }


    [Fact]
    public void Confirm_rejects_unknown_librarians_and_does_not_change_pending_request()
    {
        ApprovalRequest.Pending existing = PendingRequest();

        ConfirmReservationError error = Error(ConfirmReservationWorkflow.Confirm(
            new ConfirmReservationCommand(existing.ReservationId.ToString(), null, null, null, null, null, "B-99"),
            existing,
            Librarians,
            Policy,
            Now));

        Assert.IsType<ConfirmReservationError.UnknownLibrarian>(error);
    }


    private static ApprovalRequest.Pending PendingRequest()
    {
        ApprovalRequest.Pending pending = Assert.IsType<ApprovalRequest.Pending>(Ok(
            ConfirmReservationWorkflow.Confirm(Command(endsAt: "2026-12-08T14:00:00+02:00"), null, Librarians, Policy, Now)));
        return pending;
    }


    private static ConfirmReservationCommand Command(string endsAt = "2026-12-08T12:00:00+02:00") =>
        new(Guid.NewGuid().ToString(), "LM12345", "S-101", "Group", "2026-12-08T10:00:00+02:00", endsAt, null);


    private static T Ok<T, TError>(Result<T, TError> result)
        where T : notnull
        where TError : notnull =>
        result.Match(value => value, error => throw new Xunit.Sdk.XunitException(error.ToString() ?? "Expected success."));


    private static TError Error<T, TError>(Result<T, TError> result)
        where T : notnull
        where TError : notnull =>
        result.Match(_ => throw new Xunit.Sdk.XunitException("Expected error."), error => error);

    private static Duration Ok(Result<Duration, InvalidDuration> result) =>
        result.Match(value => value, error => throw new Xunit.Sdk.XunitException(error.ToString() ?? "Expected success."));
}
