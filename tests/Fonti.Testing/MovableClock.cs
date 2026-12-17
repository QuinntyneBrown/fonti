namespace Fonti.Testing;

/// <summary>A clock that stands still until a test moves it, so that a test can state the exact time it expects.</summary>
public sealed class MovableClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan time) => now += time;

    public override DateTimeOffset GetUtcNow() => now;

    public override long GetTimestamp() => now.UtcTicks;
}
