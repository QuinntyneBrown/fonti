using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Runs;

/// <param name="Limit">The most items to read. The run is marked truncated if there were more.</param>
/// <param name="DryRun">Read as usual, but write no file.</param>
public sealed record RunJob(string SourceId, int? Limit = null, bool DryRun = false);

/// <param name="Sample">The first items, to show.</param>
public sealed record JobReport(Run Run, Source Source, IReadOnlyList<SourceItem> Sample, bool DryRun);

/// <summary>Runs a source's adapter against the live source and writes its events (L2-015, L2-034).</summary>
public sealed class RunJobHandler(ISourceStore sources, IAdapters adapters, IPoliteHttpClient http, IEventFiles files, RunRecorder recorder, TimeProvider clock)
{
    /// <summary>The folder of a source that is in no topic.</summary>
    public const string NoTopic = "no-topic";

    private const int SampleSize = 3;

    public async Task<JobReport> HandleAsync(RunJob job, CancellationToken cancellationToken)
    {
        if (job.Limit is < 1)
        {
            throw new InvalidInputException("The limit must be at least 1.");
        }

        var source = await sources.FindAsync(job.SourceId, cancellationToken) ?? throw new SourceNotFoundException();
        RunGate.Check(source, adapters);
        List<SourceItem> sample = [];
        var run = await recorder.RecordAsync(new RunSubject(RunKind.Job, source.Id, null), async (_, stop) =>
        {
            var (count, truncated) = (0, false);
            await using var file = job.DryRun ? null : files.Create(source.Topics.FirstOrDefault()?.Slug ?? NoTopic, source.Id, clock.GetUtcNow());
            await foreach (var item in adapters.ReadAsync(source, null, new SourceClient(http, source.MaxBytes), stop).WithCancellation(stop))
            {
                if (count == job.Limit)
                {
                    truncated = true;
                    break;
                }

                count++;
                if (sample.Count < SampleSize)
                {
                    sample.Add(item);
                }

                if (file is not null)
                {
                    await file.WriteAsync(item, stop);
                }
            }

            return file is null || count == 0
                ? new RunOutcome(count, null, truncated)
                : new RunOutcome(count, await file.CommitAsync(stop), truncated);
        }, cancellationToken);
        return new JobReport(run, source, sample, job.DryRun);
    }
}
