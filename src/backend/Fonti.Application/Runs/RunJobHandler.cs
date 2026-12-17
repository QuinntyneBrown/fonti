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
/// <param name="DryRun">Read and select as usual, but write no file and save nothing for the next run.</param>
/// <param name="Full">Ignore the cursor, the saved page versions and the fingerprints, and read and write every event.</param>
public sealed record RunJob(string SourceId, int? Limit = null, bool DryRun = false, bool Full = false);

/// <param name="Sample">The first events, to show.</param>
/// <param name="NothingNew">The source answered that nothing changed, or every event was unchanged (L2-017).</param>
/// <param name="Attention">Why the source needs attention after this run, if it does (L2-035).</param>
public sealed record JobReport(Run Run, Source Source, IReadOnlyList<OggioEvent> Sample, bool DryRun, bool NothingNew = false, string? Attention = null);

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
        var nothingNew = false;
        var health = new JobRun(clock.GetUtcNow(), Succeeded: false);
        var run = await recorder.RecordAsync(new RunSubject(RunKind.Job, source.Id, null), async (_, stop) =>
        {
            List<SourceItem> items = [];
            var truncated = false;
            var cursor = new AdapterProgress(job.Full ? null : source.Cursor);
            var client = new ConditionalClient(new SourceClient(http, source.MaxBytes), job.Full ? new Dictionary<string, PageVersion>() : source.Versions);
            await foreach (var item in Watched(adapters.ReadAsync(source, cursor, client, stop), () => health = health with { Challenged = true }).WithCancellation(stop))
            {
                if (items.Count == job.Limit)
                {
                    truncated = true;
                    break;
                }

                items.Add(item);
            }

            health = health with { Items = items.Count, Unreadable = cursor.Unreadable, Complete = !truncated && !client.NotModified };
            var selected = await selection.SelectAsync(source, profile, items, zone, clock.GetUtcNow(), stop);
            Dictionary<string, string> fingerprints = [];
            List<OggioEvent> fresh = [];
            foreach (var found in selected.Events)
            {
                var fingerprint = found.Fingerprint();
                fingerprints.TryAdd(found.ExternalId, fingerprint);
                if (job.Full || source.Fingerprints.GetValueOrDefault(found.ExternalId) != fingerprint)
                {
                    fresh.Add(found);
                }
            }

            var leftOut = new Dictionary<string, int>(selected.LeftOut);
            if (selected.Events.Count - fresh.Count is > 0 and var unchanged)
            {
                leftOut[LeftOutBecause.Unchanged] = unchanged;
            }

            nothingNew = fresh.Count == 0 && (client.NotModified || selected.Events.Count > 0);
            sample = [.. fresh.Take(SampleSize)];
            string? path = null;
            if (!job.DryRun)
            {
                if (fresh.Count > 0)
                {
                    await using var file = files.Create(source.Topics.FirstOrDefault()?.Slug ?? NoTopic, source.Id, clock.GetUtcNow());
                    foreach (var written in fresh)
                    {
                        await file.WriteAsync(written, stop);
                    }

                    path = await file.CommitAsync(stop);
                }

                await sources.ChangeAsync(source.Id, s => Remember(s, cursor, client, fingerprints, truncated), stop);
            }

            return new RunOutcome(fresh.Count, path, truncated, leftOut, selected.Notes);
        }, cancellationToken);
        var attention = source.Attention;
        if (!job.DryRun)
        {
            var succeeded = run.Result is RunResult.Succeeded or RunResult.NothingNew;
            var ran = await sources.ChangeAsync(
                source.Id,
                s => s.Ran(health with { StartedAt = run.StartedAt, Succeeded = succeeded, Complete = succeeded && health.Complete }),
                CancellationToken.None);
            attention = ran?.Attention;
        }

        return new JobReport(run, source, sample, job.DryRun, nothingNew, attention);
    }

    /// <summary>Notes when the source asks for a sign-in or a bot check, which marks it at once (L2-026).</summary>
    private static async IAsyncEnumerable<SourceItem> Watched(IAsyncEnumerable<SourceItem> items, Action challenged)
    {
        await using var reading = items.GetAsyncEnumerator();
        while (true)
        {
            try
            {
                if (!await reading.MoveNextAsync())
                {
                    yield break;
                }
            }
            catch (FetchException failure) when (failure.Failure == FetchFailure.Challenged)
            {
                challenged();
                throw;
            }

            yield return reading.Current;
        }
    }

    /// <summary>
    /// What this run leaves for the next. A run that read only part of the source keeps the cursor and
    /// page versions it had, so that the next run asks again for what this one did not read (L2-019).
    /// </summary>
    private static void Remember(Source source, AdapterProgress cursor, ConditionalClient client, Dictionary<string, string> fingerprints, bool truncated)
    {
        var complete = !truncated && !client.NotModified;
        if (!complete)
        {
            foreach (var (id, fingerprint) in source.Fingerprints)
            {
                fingerprints.TryAdd(id, fingerprint);
            }
        }

        var versions = truncated ? source.Versions : client.Versions;
        if (client.NotModified && !truncated)
        {
            versions = source.Versions.Concat(client.Versions).GroupBy(v => v.Key).ToDictionary(g => g.Key, g => g.Last().Value);
        }

        source.Remember(truncated ? source.Cursor : cursor.Next, versions, fingerprints);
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
