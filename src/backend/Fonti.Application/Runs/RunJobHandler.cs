using System.Runtime.CompilerServices;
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
        HashSet<string> written = [];
        var health = new JobRun(clock.GetUtcNow(), Succeeded: false);
        var memory = await sources.MemoryAsync(source.Id, cancellationToken);
        var run = await recorder.RecordAsync(new RunSubject(RunKind.Job, source.Id, null), async (_, stop) =>
        {
            var truncated = false;
            var read = 0;
            var cursor = new AdapterProgress(job.Full ? null : memory.Cursor);
            var client = new ConditionalClient(new SourceClient(http, source.MaxBytes), job.Full ? new Dictionary<string, PageVersion>() : memory.Versions);
            async IAsyncEnumerable<SourceItem> Limited([EnumeratorCancellation] CancellationToken stopping)
            {
                await foreach (var item in Watched(adapters.ReadAsync(source, cursor, client, stopping), () => health = health with { Challenged = true }).WithCancellation(stopping))
                {
                    if (read == job.Limit)
                    {
                        truncated = true;
                        yield break;
                    }

                    read++;
                    yield return item;
                }
            }

            // Each event goes to the file as it is chosen, so that memory does not grow with the source (L2-032).
            var tally = new SelectionTally();
            Dictionary<string, string> fingerprints = [];
            List<OggioEvent> first = [];
            var (selected, fresh) = (0, 0);
            IEventFile? file = null;
            try
            {
                await foreach (var found in selection.SelectAsync(source, profile, Limited(stop), zone, clock.GetUtcNow(), tally, stop))
                {
                    selected++;
                    var fingerprint = found.Fingerprint();
                    fingerprints.TryAdd(found.ExternalId, fingerprint);
                    if (!job.Full && memory.Fingerprints.GetValueOrDefault(found.ExternalId) == fingerprint)
                    {
                        continue;
                    }

                    fresh++;
                    if (first.Count < SampleSize)
                    {
                        first.Add(found);
                    }

                    if (!job.DryRun)
                    {
                        file ??= files.Create(source.Topics.FirstOrDefault()?.Slug ?? NoTopic, source.Id, clock.GetUtcNow());
                        await file.WriteAsync(found, stop);
                        if (found.Category is { } category)
                        {
                            written.Add(category);
                        }
                    }
                }

                health = health with { Items = read, Unreadable = cursor.Unreadable, Complete = !truncated && !client.NotModified };
                var leftOut = new Dictionary<string, int>(tally.LeftOut);
                if (selected - fresh is > 0 and var unchanged)
                {
                    leftOut[LeftOutBecause.Unchanged] = unchanged;
                }

                nothingNew = fresh == 0 && (client.NotModified || selected > 0);
                sample = first;
                string? path = null;
                if (!job.DryRun)
                {
                    if (file is not null)
                    {
                        path = await file.CommitAsync(stop);
                    }

                    await sources.RememberAsync(source.Id, Next(memory, cursor, client, fingerprints, truncated), stop);
                }

                return new RunOutcome(fresh, path, truncated, leftOut, tally.Notes);
            }
            finally
            {
                if (file is not null)
                {
                    await file.DisposeAsync();
                }
            }
        }, cancellationToken);
        var attention = source.Attention;
        if (!job.DryRun)
        {
            var succeeded = run.Result is RunResult.Succeeded or RunResult.NothingNew;
            var ran = await sources.ChangeAsync(
                source.Id,
                s =>
                {
                    s.Ran(health with { StartedAt = run.StartedAt, Succeeded = succeeded, Complete = succeeded && health.Complete });
                    if (succeeded)
                    {
                        s.Wrote(written);
                    }
                },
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
    private static SourceMemory Next(SourceMemory memory, AdapterProgress cursor, ConditionalClient client, Dictionary<string, string> fingerprints, bool truncated)
    {
        var complete = !truncated && !client.NotModified;
        if (!complete)
        {
            foreach (var (id, fingerprint) in memory.Fingerprints)
            {
                fingerprints.TryAdd(id, fingerprint);
            }
        }

        var versions = truncated ? memory.Versions : client.Versions;
        if (client.NotModified && !truncated)
        {
            versions = memory.Versions.Concat(client.Versions).GroupBy(v => v.Key).ToDictionary(g => g.Key, g => g.Last().Value);
        }

        return new SourceMemory(truncated ? memory.Cursor : cursor.Next, versions, fingerprints);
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
