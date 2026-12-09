namespace StudySpaces.Hosting;

/// <summary>
/// Ceas reglabil, DOAR pentru dezvoltare: ora reală plus un decalaj setat din interfață (<c>/dev/clock</c>).
/// După setare ceasul continuă să curgă normal. Workflow-urile primesc <see cref="TimeProvider"/> și nu știu
/// dacă ora e reală sau simulată, deci regulile (fereastra de rezervare, check-in-ul) rămân neschimbate.
/// </summary>
public sealed class AdjustableClock : TimeProvider
{
    private long offsetTicks;

    public TimeSpan Offset => TimeSpan.FromTicks(Interlocked.Read(ref offsetTicks));

    public bool IsSimulated => Offset != TimeSpan.Zero;

    public override DateTimeOffset GetUtcNow() => TimeProvider.System.GetUtcNow() + Offset;

    /// <summary>Mută ceasul astfel încât "acum" să fie <paramref name="now"/>.</summary>
    public void SetNow(DateTimeOffset now) =>
        Interlocked.Exchange(ref offsetTicks, (now - TimeProvider.System.GetUtcNow()).Ticks);

    /// <summary>Revine la ora reală.</summary>
    public void Reset() => Interlocked.Exchange(ref offsetTicks, 0);
}
