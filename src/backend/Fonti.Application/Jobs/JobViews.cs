using Fonti.Application.Imports;
using Fonti.Application.Runs;
using Fonti.Application.Sources;
using Fonti.Domain.Runs;

namespace Fonti.Application.Jobs;

/// <summary>The result tabs of the Jobs screen.</summary>
public enum JobTab
{
    All,
    Running,
    Queued,
    Succeeded,
    Failed,
    Cancelled,
}

/// <param name="Topic">A topic's slug: only the runs of its sources.</param>
public sealed record JobQuery(JobTab Tab, string? Search, int Page, string? Topic = null);

/// <summary>Job runs by result. Succeeded counts the runs that found nothing new too.</summary>
public sealed record JobCounts(int All, int Running, int Queued, int Succeeded, int Failed, int Cancelled);

/// <param name="LeftOut">The items left out, for every reason.</param>
public sealed record RunLine(
    string Id, string? SourceId, string? SourceName, RunKind Kind, string? Topic, DateTimeOffset StartedAt, DateTimeOffset? EndedAt,
    RunResult Result, int Count, int LeftOut, string? Error);

public sealed record QueuedLine(string SourceId, string Name, string Host, DateTimeOffset QueuedAt);

/// <param name="EventsToday">The events today's job runs wrote.</param>
/// <param name="Queued">Every source waiting for a slot, first queued first.</param>
public sealed record JobPage(
    JobCounts Counts, int EventsToday, int Matching, int Page, int Pages, IReadOnlyList<RunLine> Rows, IReadOnlyList<QueuedLine> Queued,
    IReadOnlyList<TopicChoice> Topics);

/// <summary>One event of a run's file, as the run page's table shows it.</summary>
public sealed record EventLine(string? Title, string? Start, string? End, string? Venue, string? Area, string? Category, decimal? Price);

/// <summary>Everything the run page shows (L2-054).</summary>
/// <param name="EventCount">The events in the run's file.</param>
/// <param name="Events">The first 20 of them.</param>
/// <param name="HasFile">Whether the run's file is still where it wrote it, for Download JSON.</param>
/// <param name="CanCancel">Whether this Fonti runs the job, so that it can stop it.</param>
public sealed record RunDetails(
    RunLine Line, Uri? SourceUrl, int Requests, string? OutputPath, bool HasFile, bool Truncated, IReadOnlyDictionary<string, int> LeftOutBy,
    IReadOnlyList<string> Notes, int EventCount, IReadOnlyList<EventLine> Events, IReadOnlyList<RunLogLine> Log, bool CanCancel);

/// <summary>A source that "Run all due" would queue.</summary>
public sealed record DueSource(string Id, string Name, string Host, DateTimeOffset? DueAt);

/// <param name="Skipped">Scheduled sources that need attention, which batches skip.</param>
public sealed record DueSources(IReadOnlyList<DueSource> Due, int Skipped);

public sealed class RunNotFoundException() : FontiException("No run with that ID.");

/// <summary>Reads the Jobs screen and the run page from the catalog, the queue and the log.</summary>
public sealed class JobViews(ISourceStore sources, IRunStore runs, JobQueue queue, IRunLog log, IEventFileReader files, TimeProvider clock)
{
    public const int PageSize = 50;

    public const int FirstEvents = 20;

    public async Task<JobPage> ListAsync(JobQuery query, CancellationToken cancellationToken)
    {
        var all = await sources.ListAsync(new SourceFilter(), cancellationToken);
        var names = all.ToDictionary(s => s.Source.Id, s => s.Source.Name);
        var queued = queue.Queued.Select(job => new QueuedLine(job.SourceId, names.GetValueOrDefault(job.SourceId, job.SourceId), job.Host, job.QueuedAt)).ToList();
        var topics = await sources.ListTopicsAsync(cancellationToken);
        var bySource = Matching(query.Search, names);
        if (!string.IsNullOrEmpty(query.Topic))
        {
            var inTopic = all.Where(s => s.Source.Topics.Any(t => t.Slug == query.Topic)).Select(s => s.Source.Id).ToHashSet();
            bySource = [.. (bySource ?? [.. names.Keys]).Where(inTopic.Contains)];
        }

        var filter = new RunFilter { Kind = RunKind.Job, SourceIds = bySource };
        var counts = await runs.CountAsync(filter, cancellationToken);
        var count = (RunResult result) => counts.GetValueOrDefault(result);
        var matching = query.Tab switch
        {
            JobTab.Queued => 0,
            JobTab.Running => count(RunResult.Running),
            JobTab.Succeeded => count(RunResult.Succeeded) + count(RunResult.NothingNew),
            JobTab.Failed => count(RunResult.Failed),
            JobTab.Cancelled => count(RunResult.Cancelled),
            _ => counts.Values.Sum(),
        };
        var pages = Math.Max(1, (matching + PageSize - 1) / PageSize);
        var page = Math.Clamp(query.Page, 1, pages);
        IReadOnlyList<Run> rows = query.Tab == JobTab.Queued ? [] : await runs.ListAsync(
            filter with { Results = Results(query.Tab), Skip = (page - 1) * PageSize, Limit = PageSize }, cancellationToken);
        var now = clock.GetLocalNow();
        var today = await runs.ListAsync(
            new RunFilter { Kind = RunKind.Job, StartedSince = new DateTimeOffset(now.Date, now.Offset).ToUniversalTime(), Limit = int.MaxValue }, cancellationToken);
        return new JobPage(
            new JobCounts(counts.Values.Sum(), count(RunResult.Running), queue.Queued.Count, count(RunResult.Succeeded) + count(RunResult.NothingNew),
                count(RunResult.Failed), count(RunResult.Cancelled)),
            today.Where(r => r.Result == RunResult.Succeeded).Sum(r => r.Count),
            query.Tab == JobTab.Queued ? queued.Count : matching,
            page,
            pages,
            [.. rows.Select(run => Line(run, names))],
            bySource is null ? queued : [.. queued.Where(q => bySource.Contains(q.SourceId))],
            [.. topics.Where(t => t.Total > 0).OrderBy(t => t.Topic.Slug, StringComparer.Ordinal).Select(t => new TopicChoice(t.Topic.Slug, t.Topic.Name))]);
    }

    /// <exception cref="RunNotFoundException">No run has that ID.</exception>
    public async Task<RunDetails> FindAsync(string id, CancellationToken cancellationToken)
    {
        var run = await runs.FindAsync(id, cancellationToken) ?? throw new RunNotFoundException();
        var source = run.SourceId is { } sourceId ? await sources.FindAsync(sourceId, cancellationToken) : null;
        var names = source is null ? new Dictionary<string, string>() : new Dictionary<string, string> { [source.Id] = source.Name };
        var file = FileOf(run);
        var (count, first) = file is null ? (0, []) : await FirstEventsAsync(file, cancellationToken);
        return new RunDetails(
            Line(run, names), source?.EntryUrl, run.Requests, run.OutputPath, file is not null, run.Truncated, run.LeftOut, run.Notes, count,
            first,
            await log.ReadAsync(run, cancellationToken),
            run.Result is RunResult.Running or RunResult.Queued && run.SourceId is { } running && queue.Has(running));
    }

    /// <summary>How many events the file holds and the first of them, read one at a time; none if it no longer fits Oggio's format.</summary>
    private async Task<(int Count, List<EventLine> First)> FirstEventsAsync(string file, CancellationToken cancellationToken)
    {
        var count = 0;
        List<EventLine> first = [];
        try
        {
            await foreach (var e in files.ReadAsync(file, cancellationToken))
            {
                if (count++ < FirstEvents)
                {
                    first.Add(new EventLine(e.Title, e.Start, e.End, e.Venue, e.Area, e.Category, e.Price));
                }
            }
        }
        catch (InvalidDataException)
        {
            return (0, []);
        }

        return (count, first);
    }

    /// <summary>The run's file, if it wrote one that is still there.</summary>
    public async Task<string?> FileAsync(string id, CancellationToken cancellationToken) =>
        FileOf(await runs.FindAsync(id, cancellationToken) ?? throw new RunNotFoundException());

    /// <summary>The approved sources whose interval has passed and that wait for nothing (L2-018).</summary>
    public async Task<DueSources> DueAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var approved = await sources.ListApprovedAsync(null, cancellationToken);
        return new DueSources(
            [.. approved.Where(s => s.IsDue(now) && !queue.Has(s.Id)).OrderBy(s => s.NextRunAt).Select(s => new DueSource(s.Id, s.Name, s.EntryUrl.IdnHost, s.NextRunAt))],
            approved.Count(s => s.NeedsAttention && s.Every is not null));
    }

    private static string? FileOf(Run run) =>
        run.Result == RunResult.Succeeded && run.OutputPath is { } path && File.Exists(path) ? path : null;

    /// <summary>The sources whose name or ID has the words, or null to search none.</summary>
    private static List<string>? Matching(string? search, Dictionary<string, string> names) =>
        string.IsNullOrWhiteSpace(search)
            ? null
            : [.. names.Where(n => n.Value.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || n.Key.Equals(search.Trim(), StringComparison.OrdinalIgnoreCase)).Select(n => n.Key)];

    private static IReadOnlyList<RunResult>? Results(JobTab tab) => tab switch
    {
        JobTab.Running => [RunResult.Running],
        JobTab.Succeeded => [RunResult.Succeeded, RunResult.NothingNew],
        JobTab.Failed => [RunResult.Failed],
        JobTab.Cancelled => [RunResult.Cancelled],
        _ => null,
    };

    private static RunLine Line(Run run, IReadOnlyDictionary<string, string> names) => new(
        run.Id, run.SourceId, run.SourceId is { } id ? names.GetValueOrDefault(id) : null, run.Kind, run.Topic, run.StartedAt, run.EndedAt,
        run.Result, run.Count, run.LeftOut.Values.Sum(), run.Error);
}
