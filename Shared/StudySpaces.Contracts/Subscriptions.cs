using StudySpaces.Events;

namespace StudySpaces.Contracts;



public static class Subscriptions
{
    public static readonly SubscriptionName Approvals    = new("approvals");
    public static readonly SubscriptionName Reservations = new("reservations");
    public static readonly SubscriptionName Usage        = new("usage");
}
