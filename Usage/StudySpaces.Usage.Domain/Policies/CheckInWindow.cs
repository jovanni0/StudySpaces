namespace StudySpaces.Usage.Domain.Policies;



// Fereastra de check-in
public sealed record CheckInWindow(TimeSpan Early, TimeSpan Late)
{
    public DateTimeOffset OpensAt(DateTimeOffset startsAt) => startsAt - Early;
    public DateTimeOffset ClosesAt(DateTimeOffset startsAt) => startsAt + Late;
}
