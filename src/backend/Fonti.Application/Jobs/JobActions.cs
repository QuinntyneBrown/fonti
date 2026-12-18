using Fonti.Application.Adapters;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Jobs;

/// <summary>The job is already queued or running, or has ended, so the action does nothing.</summary>
public sealed class JobConflictException(string message) : FontiException(message);

/// <summary>Queues and cancels the jobs that fonti serve runs (L2-054).</summary>
public sealed class JobActions(ISourceStore sources, IRunStore runs, IAdapters adapters, JobQueue queue, TimeProvider clock)
{
    /// <summary>Queues one source's job, after the checks a job makes, so that a refusal shows at once.</summary>
    /// <param name="clear">Say first that the source no longer needs attention, as Retry does.</param>
    public async Task<Source> RunAsync(string id, bool clear, CancellationToken cancellationToken)
    {
        var source = await sources.FindAsync(id, cancellationToken) ?? throw new SourceNotFoundException();
        RunGate.Check(source, adapters);
        if (queue.Has(source.Id))
        {
            throw new JobConflictException($"{source.Name} is already queued or running.");
        }

        if (clear)
        {
            source = await sources.ChangeAsync(id, s => s.ClearAttention(), cancellationToken) ?? throw new SourceNotFoundException();
        }

        return queue.Add(source) ? source : throw new JobConflictException($"{source.Name} is already queued or running.");
    }

    /// <summary>Queues every due source, as the scheduler would run them.</summary>
    /// <returns>How many were queued.</returns>
    public async Task<int> RunDueAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var due = (await sources.ListApprovedAsync(null, cancellationToken)).Where(s => s.IsDue(now)).OrderBy(s => s.NextRunAt);
        return due.Count(queue.Add);
    }

    /// <summary>Stops a running job after its current request.</summary>
    public async Task CancelAsync(string runId, CancellationToken cancellationToken)
    {
        var run = await runs.FindAsync(runId, cancellationToken) ?? throw new RunNotFoundException();
        if (run.Result is not (RunResult.Running or RunResult.Queued))
        {
            throw new JobConflictException("The run had already finished. Open it to see the result.");
        }

        if (run.SourceId is not { } source || !queue.Cancel(source))
        {
            throw new JobConflictException("Fonti didn’t start this run here. Stop it with Ctrl+C where it runs.");
        }
    }
}
