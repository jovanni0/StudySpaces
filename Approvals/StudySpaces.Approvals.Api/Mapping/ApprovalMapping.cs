using StudySpaces.Approvals.Api.Models;
using StudySpaces.Approvals.Domain.Events;
using StudySpaces.Approvals.Domain.Operations;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Contracts.Events;

namespace StudySpaces.Approvals.Api.Mapping;


public static class ApprovalMapping
{
    extension(ApprovalRequest request)
    {
        public ApprovalResponse ToResponse() => request switch
        {
            ApprovalRequest.Pending pending => new ApprovalResponse(
                pending.ReservationId.Value,
                pending.StudentId.Value,
                pending.SpaceId.Value,
                pending.SpaceType.ToString(),
                pending.TimeSlot.StartsAt,
                pending.TimeSlot.EndsAt,
                "Pending",
                null,
                pending.RequestedAt,
                null,
                null),
            ApprovalRequest.Approved approved => new ApprovalResponse(
                approved.ReservationId.Value,
                approved.StudentId.Value,
                approved.SpaceId.Value,
                approved.SpaceType.ToString(),
                approved.TimeSlot.StartsAt,
                approved.TimeSlot.EndsAt,
                "Approved",
                approved.ApprovedBy.ToWireValue(),
                null,
                approved.ConfirmedAt,
                approved.ReminderAt),
            _ => throw new InvalidOperationException($"Cannot return approval state {request.GetType().Name}."),
        };
    }


    extension(ApprovalRequested requested)
    {
        public ApprovalRequestedEvent ToIntegrationEvent() => new(
            requested.ReservationId.ToString(),
            requested.StudentId.Value,
            requested.SpaceId.Value,
            requested.TimeSlot.StartsAt,
            requested.TimeSlot.EndsAt,
            requested.Duration.Minutes,
            requested.RequestedAt);
    }


    extension(ReservationConfirmed confirmed)
    {
        public ReservationConfirmedEvent ToIntegrationEvent() => new(
            confirmed.ReservationId.ToString(),
            confirmed.StudentId.Value,
            confirmed.SpaceId.Value,
            confirmed.TimeSlot.StartsAt,
            confirmed.TimeSlot.EndsAt,
            confirmed.ApprovedBy.ToWireValue(),
            confirmed.ConfirmedAt,
            confirmed.ReminderAt);
    }


    extension(ApprovalRequest.Pending pending)
    {
        public ApprovalRequestedEvent ToIntegrationEvent() => pending.ToEvent().ToIntegrationEvent();
    }


    extension(ApprovalRequest.Approved approved)
    {
        public ReservationConfirmedEvent ToIntegrationEvent() => approved.ToEvent().ToIntegrationEvent();
    }
}
