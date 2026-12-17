using Fonti.Infrastructure.Http;

namespace Fonti.Infrastructure.Tests.Fakes;

/// <summary>A clock that moves only when Fonti pauses, so that waiting takes no time in a test.</summary>
internal sealed class FakeClock : TimeProvider, IPause
{
    private DateTimeOffset now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    public List<TimeSpan> Pauses { get; } = [];

    public override DateTimeOffset GetUtcNow() => now;

    public override long GetTimestamp() => now.UtcTicks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan time) => now += time;

    public Task WaitAsync(TimeSpan time, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Pauses.Add(time);
        now += time;
        return Task.CompletedTask;
    }
}
