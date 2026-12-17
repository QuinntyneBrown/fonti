using Fonti.Application.Adapters;
using Fonti.Application.Events;
using Fonti.Application.Fetching;
using Fonti.Application.Profiles;
using Fonti.Application.Sources;
using Fonti.Domain.Events;
using Fonti.Domain.Profiles;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Runs;

/// <param name="Limit">The most items to read. The run is marked truncated if there were more.</param>
/// <param name="DryRun">Read and select as usual, but write no file.</param>
public sealed record RunJob(string SourceId, int? Limit = null, bool DryRun = false);

/// <param name="Sample">The first events, to show.</param>
public sealed record JobReport(Run Run, Source Source, IReadOnlyList<OggioEvent> Sample, bool DryRun);

/// <summary>
/// Runs a source's adapter against the live source, selects the events its profile covers and writes
/// them in Oggio's format (L2-015, L2-020, L2-034, L2-050).
/// </summary>
public sealed class RunJobHandler(
    ISourceStore sources, IAdapters adapters, IPoliteHttpClient http, IEventFiles files, IProfileStore profiles, EventSelection selection,
    RunRecorder recorder, TimeProvider clock)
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
        var profile = await ProfileOfAsync(source, cancellationToken);
        var zone = profile is null ? clock.LocalTimeZone : TimeZoneInfo.FindSystemTimeZoneById(profile.TimeZone);
        IReadOnlyList<OggioEvent> sample = [];
        var run = await recorder.RecordAsync(new RunSubject(RunKind.Job, source.Id, null), async (_, stop) =>
        {
            List<SourceItem> items = [];
            var truncated = false;
            await foreach (var item in adapters.ReadAsync(source, null, new SourceClient(http, source.MaxBytes), stop).WithCancellation(stop))
            {
                if (items.Count == job.Limit)
                {
                    truncated = true;
                    break;
                }

                items.Add(item);
            }

            var selected = await selection.SelectAsync(source, profile, items, zone, clock.GetUtcNow(), stop);
            sample = [.. selected.Events.Take(SampleSize)];
            string? path = null;
            if (!job.DryRun && selected.Events.Count > 0)
            {
                await using var file = files.Create(source.Topics.FirstOrDefault()?.Slug ?? NoTopic, source.Id, clock.GetUtcNow());
                foreach (var written in selected.Events)
                {
                    await file.WriteAsync(written, stop);
                }

                path = await file.CommitAsync(stop);
            }

            return new RunOutcome(selected.Events.Count, path, truncated, selected.LeftOut, selected.Notes);
        }, cancellationToken);
        return new JobReport(run, source, sample, job.DryRun);
    }

    /// <summary>The profile of the first of the source's topics that has one. A topic made from a profile has its ID.</summary>
    private async Task<Profile?> ProfileOfAsync(Source source, CancellationToken cancellationToken)
    {
        foreach (var topic in source.Topics)
        {
            try
            {
                return await profiles.LoadAsync(topic.Slug, cancellationToken);
            }
            catch (InvalidInputException)
            {
                // No profile has this topic's ID.
            }
        }

        return null;
    }
}
