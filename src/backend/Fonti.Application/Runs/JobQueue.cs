using Fonti.Domain.Sources;
using Microsoft.Extensions.Logging;

namespace Fonti.Application.Runs;

/// <summary>A source waiting for a free slot.</summary>
public sealed record QueuedJob(string SourceId, string Host, DateTimeOffset QueuedAt);

/// <summary>
/// The jobs fonti serve runs for the web interface: queued, then run as a batch runs them, up to 4
/// at once and never 2 against one host (L2-054, L2-016). A running job can be cancelled (L2-034).
/// </summary>
public sealed partial class JobQueue(IJobRunner jobs, TimeProvider clock, ILogger<JobQueue> log) : IDisposable
{
    private readonly List<QueuedJob> waiting = [];
    private readonly Dictionary<string, Running> running = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource stopping = new();
    private readonly Lock gate = new();

    /// <summary>The sources waiting for a slot, first queued first.</summary>
    public IReadOnlyList<QueuedJob> Queued
    {
        get
        {
            lock (gate)
            {
                return [.. waiting];
            }
        }
    }

    /// <summary>Whether the source is waiting, or running here.</summary>
    public bool Has(string sourceId)
    {
        lock (gate)
        {
            return running.ContainsKey(sourceId) || waiting.Any(job => job.SourceId == sourceId);
        }
    }

    public bool IsQueued(string sourceId)
    {
        lock (gate)
        {
            return waiting.Any(job => job.SourceId == sourceId);
        }
    }

    /// <returns>False if the source is already queued or running.</returns>
    public bool Add(Source source)
    {
        lock (gate)
        {
            if (running.ContainsKey(source.Id) || waiting.Any(job => job.SourceId == source.Id))
            {
                return false;
            }

            waiting.Add(new QueuedJob(source.Id, source.EntryUrl.IdnHost, clock.GetUtcNow()));
            Start();
            return true;
        }
    }

    /// <summary>Takes a waiting source out of the queue, or stops its running job after its current request.</summary>
    /// <returns>False if Fonti is running no such job here.</returns>
    public bool Cancel(string sourceId)
    {
        lock (gate)
        {
            if (waiting.RemoveAll(job => job.SourceId == sourceId) > 0)
            {
                return true;
            }

            if (running.TryGetValue(sourceId, out var job))
            {
                job.Stop.Cancel();
                return true;
            }

            return false;
        }
    }

    /// <summary>Ends when no job waits or runs, such as for a test.</summary>
    public async Task IdleAsync()
    {
        while (true)
        {
            Task[] busy;
            lock (gate)
            {
                busy = [.. running.Values.Select(job => job.Done)];
            }

            if (busy.Length == 0)
            {
                return;
            }

            await Task.WhenAll(busy);
        }
    }

    public void Dispose()
    {
        stopping.Cancel();
        stopping.Dispose();
    }

    /// <summary>Starts every waiting job that has a slot and whose host is free.</summary>
    private void Start()
    {
        while (running.Count < Batch.AtOnce
            && waiting.FirstOrDefault(job => !running.Values.Any(r => string.Equals(r.Host, job.Host, StringComparison.OrdinalIgnoreCase))) is { } next)
        {
            waiting.Remove(next);
            var stop = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token);
            var started = new TaskCompletionSource();
            running[next.SourceId] = new Running(next.Host, stop, started.Task);
            _ = RunAsync(next, stop, started);
        }
    }

    private async Task RunAsync(QueuedJob job, CancellationTokenSource stop, TaskCompletionSource done)
    {
        await Task.Yield();
        try
        {
            await jobs.RunAsync(new RunJob(job.SourceId), stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // The run record says it was cancelled.
        }
        catch (Exception problem)
        {
            // One job that breaks, such as on a locked catalog, must not stop the queue.
            Broke(problem, job.SourceId);
        }
        finally
        {
            lock (gate)
            {
                running.Remove(job.SourceId);
                Start();
            }

            stop.Dispose();
            done.SetResult();
        }
    }

    [LoggerMessage(LogLevel.Error, "The queued job for {Source} broke")]
    private partial void Broke(Exception problem, string source);

    private sealed record Running(string Host, CancellationTokenSource Stop, Task Done);
}
