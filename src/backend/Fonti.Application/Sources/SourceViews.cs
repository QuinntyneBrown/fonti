using Fonti.Application.Runs;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>The tabs of the Sources screen (L2-055).</summary>
public enum SourceTab
{
    All,
    Approved,
    Attention,
    Review,
    Rejected,
    Retired,
}

/// <param name="Search">Part of a name or address, case ignored.</param>
/// <param name="Page">From 1.</param>
/// <param name="Topic">A topic's slug.</param>
/// <param name="Category">A category's name, as the source's events carry it.</param>
public sealed record SourceQuery(
    SourceTab Tab = SourceTab.All, string? Search = null, int Page = 1, SourceType? Type = null, string? Topic = null, string? Category = null);

/// <summary>What the filter menus offer: only the types, topics and categories the catalog holds (L2-055).</summary>
public sealed record SourceChoices(IReadOnlyList<SourceType> Types, IReadOnlyList<TopicChoice> Topics, IReadOnlyList<string> Categories);

public sealed record TopicChoice(string Slug, string Name);

/// <summary>One page of the Sources screen.</summary>
/// <param name="Counts">How many sources each tab holds with the filters, before the search.</param>
/// <param name="Matching">How many match the tab and the search.</param>
/// <param name="NeedAttention">Every source that needs attention, for "Needs you" (L2-035).</param>
public sealed record SourcePage(
    IReadOnlyDictionary<SourceTab, int> Counts, int Matching, int Page, int Pages, IReadOnlyList<SourceLine> Rows, IReadOnlyList<SourceLine> NeedAttention, SourceChoices Choices);

/// <param name="LastCount">Events the last run wrote, when it is one of the last 30 days' runs.</param>
/// <param name="Queued">Whether it waits in fonti serve's queue for a slot (L2-054).</param>
/// <param name="Health">The share of the last 30 days' finished runs that worked, from 0 to 100, or null if none ran.</param>
public sealed record SourceLine(
    string Id, string Name, Uri Url, SourceType Type, SourceState State, string? Attention, int FailuresInARow,
    int? EveryMinutes, DateTimeOffset? NextRunAt, DateTimeOffset? LastRunAt, RunResult? LastResult, int? LastCount, string? LastError,
    int? Health, IReadOnlyList<string> Topics, string? Adapter, bool Queued);

/// <summary>Everything the drawer shows about one source (L2-055, L2-008).</summary>
/// <param name="RecentRuns">The last 10 runs, newest first.</param>
/// <param name="RunCount">Every run it has had.</param>
/// <param name="EventsWritten">Every event its runs wrote.</param>
/// <param name="LastGood">Its last run that wrote events.</param>
public sealed record SourceDetails(
    SourceLine Line, string? Description, string? Reason, SourceAccess Access, string? ApiKeyEnv,
    DateTimeOffset? ApprovedAt, ApprovedBy? ApprovedBy, IReadOnlyList<string> ApprovalRules, string? WaitsBecause,
    DateTimeOffset? RejectedAt, string? RejectedReason, DateTimeOffset? RetiredAt, DateTimeOffset? AttentionSince,
    DateTimeOffset? AdapterTestedAt, Uri? TermsUrl, TermsVerdict? Terms, string? TermsQuote, string? Robots,
    string? RateLimit, DateTimeOffset? SampledAt, IReadOnlyList<SampleItem> Sample, string? SampleNote,
    IReadOnlyList<SourceRun> RecentRuns, int RunCount, int EventsWritten, SourceRun? LastGood);

public sealed record SourceRun(
    string Id, RunResult Result, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, int Count, int LeftOut, string? Error);

/// <summary>Reads the Sources screen and the source drawer from the catalog.</summary>
public sealed class SourceViews(ISourceStore sources, IRunStore runs, JobQueue queue, TimeProvider clock)
{
    public const int PageSize = 50;

    private static readonly TimeSpan HealthWindow = TimeSpan.FromDays(30);

    public async Task<SourcePage> ListAsync(SourceQuery query, CancellationToken cancellationToken)
    {
        var all = await sources.ListAsync(new SourceFilter(), cancellationToken);
        var filtered = all.Where(s => (query.Type is not { } type || s.Source.Type == type)
            && (string.IsNullOrEmpty(query.Topic) || s.Source.Topics.Any(t => t.Slug == query.Topic))
            && (string.IsNullOrEmpty(query.Category) || s.Source.Categories.Contains(query.Category))).ToList();
        var counts = Enum.GetValues<SourceTab>().ToDictionary(tab => tab, tab => filtered.Count(s => In(s.Source, tab)));
        var search = query.Search?.Trim();
        var matching = filtered
            .Where(s => In(s.Source, query.Tab))
            .Where(s => string.IsNullOrEmpty(search)
                || s.Source.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || s.Source.EntryUrl.AbsoluteUri.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var pages = Math.Max(1, (matching.Count + PageSize - 1) / PageSize);
        var page = Math.Clamp(query.Page, 1, pages);
        var shown = matching.Skip((page - 1) * PageSize).Take(PageSize).ToList();
        var attention = all.Where(s => s.Source.NeedsAttention).OrderByDescending(s => s.Source.AttentionSince).ToList();

        // Only the runs of the sources shown, so that a page costs the same however many runs the catalog holds (L2-060).
        var recent = await RecentAsync([.. shown.Concat(attention).Select(s => s.Source.Id).Distinct()], cancellationToken);
        return new SourcePage(
            counts,
            matching.Count,
            page,
            pages,
            [.. shown.Select(s => Line(s.Source, s.LastRun, recent))],
            [.. attention.Select(s => Line(s.Source, s.LastRun, recent))],
            Choices(all));
    }

    private static SourceChoices Choices(IReadOnlyList<SourceSummary> all) => new(
        [.. all.Select(s => s.Source.Type).Distinct().Order()],
        [.. all.SelectMany(s => s.Source.Topics).DistinctBy(t => t.Slug).OrderBy(t => t.Slug, StringComparer.Ordinal).Select(t => new TopicChoice(t.Slug, t.Name))],
        [.. all.SelectMany(s => s.Source.Categories).Distinct().Order(StringComparer.Ordinal)]);

    public async Task<SourceDetails> FindAsync(string id, CancellationToken cancellationToken)
    {
        var source = await sources.FindAsync(id, cancellationToken) ?? throw new SourceNotFoundException();
        var history = await runs.ListAsync(new RunFilter { SourceId = source.Id, Limit = int.MaxValue }, cancellationToken);
        var recent = await RecentAsync([source.Id], cancellationToken);
        var lastGood = history.FirstOrDefault(r => r.Result == RunResult.Succeeded);
        return new SourceDetails(
            Line(source, history.FirstOrDefault()?.Result, recent),
            source.Description, source.Reason, source.Access, source.ApiKey?.Name,
            source.ApprovedAt, source.ApprovedBy, source.ApprovalRules, source.WaitsBecause,
            source.RejectedAt, source.RejectedReason, source.RetiredAt, source.AttentionSince,
            source.AdapterTestedAt, source.TermsUrl, source.Terms, source.TermsQuote, source.RobotsVerdict,
            source.RateLimit, source.SampledAt, source.Sample, source.SampleNote,
            [.. history.Take(10).Select(Run)],
            history.Count,
            history.Where(r => r.Result == RunResult.Succeeded).Sum(r => r.Count),
            lastGood is null ? null : Run(lastGood));
    }

    /// <summary>The last 30 days of job runs of these sources, by source.</summary>
    private async Task<ILookup<string, Run>> RecentAsync(IReadOnlyList<string> sourceIds, CancellationToken cancellationToken)
    {
        var found = await runs.ListAsync(
            new RunFilter { SourceIds = sourceIds, Kind = RunKind.Job, StartedSince = clock.GetUtcNow() - HealthWindow, Limit = int.MaxValue },
            cancellationToken);
        return found.Where(r => r.SourceId is not null).ToLookup(r => r.SourceId!);
    }

    private static bool In(Source source, SourceTab tab) => tab switch
    {
        SourceTab.Approved => source.State == SourceState.Approved,
        SourceTab.Attention => source.NeedsAttention,
        SourceTab.Review => source.State == SourceState.Proposed,
        SourceTab.Rejected => source.State == SourceState.Rejected,
        SourceTab.Retired => source.State == SourceState.Retired,
        _ => true,
    };

    private SourceLine Line(Source source, RunResult? lastResult, ILookup<string, Run> recent)
    {
        var runs = recent[source.Id].ToList();
        var last = runs.FirstOrDefault();
        var finished = runs.Where(r => r.Result is not (RunResult.Running or RunResult.Queued or RunResult.Cancelled)).ToList();
        int? health = finished.Count == 0
            ? null
            : (int)Math.Round(100.0 * finished.Count(r => r.Result is RunResult.Succeeded or RunResult.NothingNew) / finished.Count);
        return new SourceLine(
            source.Id, source.Name, source.EntryUrl, source.Type, source.State, source.Attention, source.FailuresInARow,
            source.EveryMinutes, source.NextRunAt, source.LastRunAt, last?.Result ?? lastResult, last?.Count, last?.Error,
            health, [.. source.Topics.Select(t => t.Name)], source.Adapter, queue.IsQueued(source.Id));
    }

    private static SourceRun Run(Run run) =>
        new(run.Id, run.Result, run.StartedAt, run.EndedAt, run.Count, run.LeftOut.Values.Sum(), run.Error);
}
