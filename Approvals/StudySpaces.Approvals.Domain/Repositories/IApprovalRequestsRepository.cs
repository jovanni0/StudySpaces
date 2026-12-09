using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Repositories;


public interface IApprovalRequestsRepository
{
    Task<ApprovalRequest?> GetByReservationIdAsync(ReservationId reservationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ApprovalRequest.Pending>> GetPendingAsync(CancellationToken cancellationToken);
    Task<bool> TrySaveAsync(ApprovalRequest request, CancellationToken cancellationToken);
}
