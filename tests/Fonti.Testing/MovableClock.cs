namespace Fonti.Testing;

/// <summary>The real clock, which a test can move forward.</summary>
public sealed class MovableClock : TimeProvider
{
    private TimeSpan moved;

    public void Advance(TimeSpan time) => moved += time;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + moved;

    public override long GetTimestamp() => base.GetTimestamp() + (long)(moved.TotalSeconds * TimestampFrequency);
}
