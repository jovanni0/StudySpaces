namespace StudySpaces.Reservations.Domain.Tests.Workflows;



internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
