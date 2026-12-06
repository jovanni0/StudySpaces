namespace StudySpaces.Reservations.Domain.ValueObjects;



public enum ReservationStatus
{
    Requested,
    PendingApproval,
    Confirmed,
    Used,
    Cancelled,
}
