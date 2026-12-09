using System.Globalization;
using StudySpaces.Approvals.Data.Entities;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Data.Mapping;


internal static class ApprovalEntityMapping
{
    public static ApprovalRequest ToDomain(ApprovalRequestEntity entity)
    {
        ReservationId reservationId = ReservationId.Create(entity.ReservationId)
            .GetValueOrThrow(_ => Corrupt("ReservationId", entity.ReservationId.ToString()));
        StudentId studentId = StudentId.Create(entity.StudentId)
            .GetValueOrThrow(_ => Corrupt("StudentId", entity.StudentId));
        SpaceId spaceId = SpaceId.Create(entity.SpaceId)
            .GetValueOrThrow(_ => Corrupt("SpaceId", entity.SpaceId));
        SpaceType spaceType = ParseSpaceType(entity.SpaceType);
        TimeSlot timeSlot = TimeSlot.Create(entity.StartsAt, entity.EndsAt)
            .GetValueOrThrow(error => Corrupt("TimeSlot", error.ToMessage()));
        Duration duration = Duration.Create(entity.DurationMinutes)
            .GetValueOrThrow(_ => Corrupt("DurationMinutes", entity.DurationMinutes.ToString(CultureInfo.InvariantCulture)));
        if (Duration.Of(timeSlot) != duration)
        {
            throw Corrupt("DurationMinutes", entity.DurationMinutes.ToString(CultureInfo.InvariantCulture));
        }

        return entity.Status switch
        {
            ApprovalStatusColumn.Pending when entity.RequestedAt is DateTimeOffset requestedAt =>
                new ApprovalRequest.Pending(reservationId, studentId, spaceId, spaceType, timeSlot, duration, requestedAt),
            ApprovalStatusColumn.Approved when entity.ApprovedBy is not null &&
                                               entity.ConfirmedAt is DateTimeOffset confirmedAt &&
                                               entity.ReminderAt is DateTimeOffset reminderAt =>
                new ApprovalRequest.Approved(
                    reservationId,
                    studentId,
                    spaceId,
                    spaceType,
                    timeSlot,
                    duration,
                    ParseApprovedBy(entity.ApprovedBy),
                    confirmedAt,
                    reminderAt),
            _ => throw Corrupt("Status", entity.Status),
        };
    }


    public static ApprovalRequestEntity ToEntity(ApprovalRequest request) =>
        request switch
        {
            ApprovalRequest.Pending pending => new ApprovalRequestEntity
            {
                ReservationId = pending.ReservationId.Value,
                StudentId = pending.StudentId.Value,
                SpaceId = pending.SpaceId.Value,
                SpaceType = pending.SpaceType.ToString(),
                StartsAt = pending.TimeSlot.StartsAt,
                EndsAt = pending.TimeSlot.EndsAt,
                DurationMinutes = pending.Duration.Minutes,
                Status = ApprovalStatusColumn.Pending,
                RequestedAt = pending.RequestedAt,
            },
            ApprovalRequest.Approved approved => new ApprovalRequestEntity
            {
                ReservationId = approved.ReservationId.Value,
                StudentId = approved.StudentId.Value,
                SpaceId = approved.SpaceId.Value,
                SpaceType = approved.SpaceType.ToString(),
                StartsAt = approved.TimeSlot.StartsAt,
                EndsAt = approved.TimeSlot.EndsAt,
                DurationMinutes = approved.Duration.Minutes,
                Status = ApprovalStatusColumn.Approved,
                ApprovedBy = approved.ApprovedBy.ToWireValue(),
                ConfirmedAt = approved.ConfirmedAt,
                ReminderAt = approved.ReminderAt,
            },
            _ => throw new InvalidOperationException($"Cannot persist approval state {request.GetType().Name}."),
        };


    private static SpaceType ParseSpaceType(string raw) => raw switch
    {
        "Individual" => SpaceType.Individual,
        "Group" => SpaceType.Group,
        _ => throw Corrupt("SpaceType", raw),
    };


    private static ApprovedBy ParseApprovedBy(string raw) =>
        raw == "Automatic"
            ? new ApprovedBy.Automatic()
            : LibrarianId.Create(raw).Match<ApprovedBy>(
                id => new ApprovedBy.Librarian(id),
                _ => throw Corrupt("ApprovedBy", raw));


    private static InvalidDataException Corrupt(string field, string value) =>
        new($"Valoare invalidă în baza de date pentru {field}: '{value}'.");
}
