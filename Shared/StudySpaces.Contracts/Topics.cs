using StudySpaces.Events;

namespace StudySpaces.Contracts;



public static class Topics
{
    public static readonly TopicName Reservations = new("reservations");
    public static readonly TopicName Approvals    = new("approvals");
    public static readonly TopicName Usage        = new("usage");
}
