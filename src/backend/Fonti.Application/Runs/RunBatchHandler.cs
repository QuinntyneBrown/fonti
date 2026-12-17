using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Application.Runs;

/// <summary>What one job of a batch came to. A source that may not run fails with the reason.</summary>
public sealed record JobOutcome(string SourceId, RunResult Result, int Count, string? Error)
{
    /// <summary>Succeeded, with or without new events.</summary>
    public bool Succeeded => Result is RunResult.Succeeded or RunResult.NothingNew;
}

/// <summary>Runs one job in its own scope, so that jobs can run together.</summary>
public interface IJobRunner
{
    Task<JobOutcome> RunAsync(RunJob job, CancellationToken cancellationToken);
}

public sealed class ScopedJobRunner(IServiceScopeFactory scopes) : IJobRunner
{
    public async Task<JobOutcome> RunAsync(RunJob job, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        try
        {
            var run = (await scope.ServiceProvider.GetRequiredService<RunJobHandler>().HandleAsync(job, cancellationToken)).Run;
            return new JobOutcome(job.SourceId, run.Result, run.Count, run.Error);
        }
        catch (FontiException refused)
        {
            return new JobOutcome(job.SourceId, RunResult.Failed, 0, refused.Message);
        }
    }
}

/// <param name="Topic">Run every approved source in this topic.</param>
/// <param name="Due">Run every approved source whose interval has passed.</param>
public sealed record RunBatch(string? Topic, bool Due, int? Limit = null, bool DryRun = false, bool Full = false);

public sealed record BatchEntry(Source Source, JobOutcome Outcome);

/// <param name="Skipped">Sources the batch would have run but which need attention (L2-035).</param>
public sealed record BatchReport(IReadOnlyList<BatchEntry> Entries, IReadOnlyList<Source> Skipped)
{
    public int Succeeded => Entries.Count(e => e.Outcome.Succeeded);

    public int Failed => Entries.Count - Succeeded;
}

/// <summary>fonti run --topic and --due, and the worker's scheduled runs (L2-016, L2-018).</summary>
public sealed class RunBatchHandler(ISourceStore sources, IJobRunner jobs, TimeProvider clock)
{
    public async Task<BatchReport> HandleAsync(RunBatch batch, CancellationToken cancellationToken)
    {
        if (batch.Limit is < 1)
        {
            throw new InvalidInputException("The limit must be at least 1.");
        }

        if (batch.Topic is { } topic && !(await sources.ListTopicsAsync(cancellationToken)).Any(t => t.Topic.Slug == topic))
        {
            throw new InvalidInputException($"No topic is named {topic}.");
        }

        var approved = await sources.ListApprovedAsync(batch.Topic, cancellationToken);
        var now = clock.GetUtcNow();
        var skipped = approved.Where(s => s.NeedsAttention && (!batch.Due || s.Every is not null)).ToList();
        var chosen = approved.Where(s => !s.NeedsAttention && (!batch.Due || s.IsDue(now))).ToList();
        var outcomes = await Batch.RunAsync(
            chosen,
            source => source.EntryUrl.IdnHost,
            (source, stop) => jobs.RunAsync(new RunJob(source.Id, batch.Limit, batch.DryRun, batch.Full), stop),
            cancellationToken);
        return new BatchReport([.. chosen.Zip(outcomes, (source, outcome) => new BatchEntry(source, outcome))], skipped);
    }
}
