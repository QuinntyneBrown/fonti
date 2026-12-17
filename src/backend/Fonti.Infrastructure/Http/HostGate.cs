using System.Collections.Concurrent;

namespace Fonti.Infrastructure.Http;

/// <summary>
/// Lets one request at a time through to each host, and keeps the required time between the end of
/// one and the start of the next (L2-024). One gate serves the whole process.
/// </summary>
public sealed class HostGate(TimeProvider clock, IPause pause)
{
    private readonly ConcurrentDictionary<string, Host> hosts = [];

    /// <summary>Waits for the host's turn. Dispose the turn when the response has been read.</summary>
    public async Task<IDisposable> EnterAsync(string name, TimeSpan delay, CancellationToken cancellationToken)
    {
        var host = hosts.GetOrAdd(name, _ => new Host());
        await host.Turn.WaitAsync(cancellationToken);
        try
        {
            var next = host.LastEnded + delay;
            var wait = (next > host.HeldUntil ? next : host.HeldUntil) - clock.GetUtcNow();
            if (wait > TimeSpan.Zero)
            {
                await pause.WaitAsync(wait, cancellationToken);
            }

            return new Lease(host, clock);
        }
        catch
        {
            host.Turn.Release();
            throw;
        }
    }

    /// <summary>Holds every request to the host for as long as it asked. Call it during the host's turn.</summary>
    public void Hold(string name, TimeSpan time) => hosts.GetOrAdd(name, _ => new Host()).HeldUntil = clock.GetUtcNow() + time;

    private sealed class Host
    {
        public SemaphoreSlim Turn { get; } = new(1, 1);

        public DateTimeOffset LastEnded { get; set; } = DateTimeOffset.UnixEpoch;

        public DateTimeOffset HeldUntil { get; set; }
    }

    private sealed class Lease(Host host, TimeProvider clock) : IDisposable
    {
        public void Dispose()
        {
            host.LastEnded = clock.GetUtcNow();
            host.Turn.Release();
        }
    }
}
