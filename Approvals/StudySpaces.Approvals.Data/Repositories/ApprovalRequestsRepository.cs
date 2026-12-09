using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using StudySpaces.Approvals.Data.Entities;
using StudySpaces.Approvals.Data.Mapping;
using StudySpaces.Approvals.Domain.Repositories;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Data.Repositories;


internal sealed class ApprovalRequestsRepository(ApprovalContext context) : IApprovalRequestsRepository
{
    public async Task<ApprovalRequest?> GetByReservationIdAsync(
        ReservationId reservationId,
        CancellationToken cancellationToken)
    {
        ApprovalRequestEntity? entity = await context.ApprovalRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(request => request.ReservationId == reservationId.Value, cancellationToken);

        return entity is null ? null : ApprovalEntityMapping.ToDomain(entity);
    }


    public async Task<IReadOnlyList<ApprovalRequest.Pending>> GetPendingAsync(CancellationToken cancellationToken)
    {
        List<ApprovalRequestEntity> entities = await context.ApprovalRequests
            .AsNoTracking()
            .Where(request => request.Status == ApprovalStatusColumn.Pending)
            .OrderBy(request => request.StartsAt)
            .ToListAsync(cancellationToken);

        return entities
            .Select(ApprovalEntityMapping.ToDomain)
            .Cast<ApprovalRequest.Pending>()
            .ToArray();
    }


    public async Task<bool> TrySaveAsync(ApprovalRequest request, CancellationToken cancellationToken)
    {
        Guid reservationId = request switch
        {
            ApprovalRequest.Pending pending => pending.ReservationId.Value,
            ApprovalRequest.Approved approved => approved.ReservationId.Value,
            _ => throw new InvalidOperationException($"Cannot persist approval state {request.GetType().Name}."),
        };

        ApprovalRequestEntity? current = await context.ApprovalRequests
            .SingleOrDefaultAsync(entity => entity.ReservationId == reservationId, cancellationToken);

        ApprovalRequestEntity replacement = ApprovalEntityMapping.ToEntity(request);
        if (current is null)
        {
            context.ApprovalRequests.Add(replacement);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                context.Entry(replacement).State = EntityState.Detached;
                return false;
            }
        }

        if (request is not ApprovalRequest.Approved approvedRequest || current.Status != ApprovalStatusColumn.Pending)
        {
            return false;
        }

        int updated = await context.ApprovalRequests
            .Where(entity => entity.ReservationId == reservationId && entity.Status == ApprovalStatusColumn.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entity => entity.Status, ApprovalStatusColumn.Approved)
                .SetProperty(entity => entity.ApprovedBy, approvedRequest.ApprovedBy.ToWireValue())
                .SetProperty(entity => entity.RequestedAt, (DateTimeOffset?)null)
                .SetProperty(entity => entity.ConfirmedAt, approvedRequest.ConfirmedAt)
                .SetProperty(entity => entity.ReminderAt, approvedRequest.ReminderAt),
                cancellationToken);
        return updated == 1;
    }


    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
