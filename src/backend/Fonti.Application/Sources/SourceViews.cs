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

/// <summary>What the filter menus offer: only the types, topics and categories the catalog holds (L2-055).</summary>
public sealed record SourceChoices(
    IReadOnlyList<SourceType> Types, IReadOnlyList<TopicChoice> Topics, IReadOnlyList<string> Categories, IReadOnlyList<string> Tags, IReadOnlyList<CollectionChoice> Collections);

public sealed record CollectionChoice(string Id, string Name);

public sealed record TopicChoice(string Slug, string Name);

/// <summary>One page of the Sources screen.</summary>
/// <param name="Counts">How many sources each tab holds with the filters, before the search.</param>
/// <param name="Matching">How many match the tab and the search.</param>
/// <param name="NeedAttention">Every source that needs attention, for "Needs you" (L2-035).</param>
/// <param name="PlainSearch">The search could not be read by its rules and was searched as plain words (L2-065).</param>
/// <param name="FilterCounts">When nothing matches: how many sources each filter in use alone would match (L2-066).</param>
public sealed record SourcePage(
    IReadOnlyDictionary<SourceTab, int> Counts, int Matching, int Page, int Pages, IReadOnlyList<SourceLine> Rows, IReadOnlyList<SourceLine> NeedAttention, SourceChoices Choices,
    bool PlainSearch, IReadOnlyDictionary<string, int>? FilterCounts);

/// <param name="LastCount">Events the last run wrote, when it is one of the last 30 days' runs.</param>
/// <param name="Queued">Whether it waits in fonti serve's queue for a slot (L2-054).</param>
/// <param name="Health">The share of the last 30 days' finished runs that worked, from 0 to 100, or null if none ran.</param>
/// <param name="Score">The score the owner set, or else the computed one, or null if it is not scored (L2-064).</param>
/// <param name="ScoreSet">The owner set the score.</param>
/// <param name="MatchedIn">The fields other than its name and address that the search matched (L2-065).</param>
public sealed record SourceLine(
    string Id, string Name, Uri Url, SourceType Type, SourceState State, string? Attention, int FailuresInARow,
    int? EveryMinutes, DateTimeOffset? NextRunAt, DateTimeOffset? LastRunAt, RunResult? LastResult, int? LastCount, string? LastError,
    int? Health, IReadOnlyList<string> Topics, string? Adapter, bool Queued,
    int? Score, bool ScoreSet, bool Favourite, int? Rating, IReadOnlyList<string> Tags, Visibility Visibility, bool Troubleshooting,
    SourceHealthState HealthState, string Domain, DateTimeOffset? FoundAt, DateTimeOffset? AttentionSince, int EventsWritten, SourceAccess Access,
    IReadOnlyList<string> MatchedIn);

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
    IReadOnlyList<SourceRun> RecentRuns, int RunCount, int EventsWritten, SourceRun? LastGood,
    QualityScore? Score, RunStats Stats, string? ScoreReason, string? Note, DateTimeOffset? NoteChangedAt,
    IReadOnlyList<TroubleshootingEntry> TroubleshootingLog, DateTimeOffset? SnoozedUntil, DateTimeOffset? RecoveredAt,
    IReadOnlyList<CollectionChoice> Collections, IReadOnlyList<SourceNeighbour> SameDomain);

/// <summary>Another source on the same domain (L2-075).</summary>
public sealed record SourceNeighbour(string Id, string Name, SourceState State, int? Score);

public sealed record SourceRun(
    string Id, RunResult Result, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, int Count, int LeftOut, string? Error);


/// <summary>Reads the Sources screen and the source drawer from the catalog.</summary>
public sealed class SourceViews(SourceCatalog catalog, IRunStore runs, JobQueue queue, TimeProvider clock)
{
    public const int PageSize = 50;

    private static readonly TimeSpan HealthWindow = TimeSpan.FromDays(30);

    public async Task<SourcePage> ListAsync(SourceCriteria criteria, CancellationToken cancellationToken)
    {
        var all = await catalog.ReadAsync(cancellationToken);
        var then = await ScoresThenAsync(criteria, cancellationToken);
        var filtered = all.Where(s => Passes(s, criteria, then)).ToList();
        var counts = Enum.GetValues<SourceTab>().ToDictionary(tab => tab, tab => filtered.Count(s => In(s.Source, tab)));
        var matching = Sorted(Searched(filtered.Where(s => In(s.Source, criteria.Tab)), criteria.Search), criteria).ToList();
        var pages = Math.Max(1, (matching.Count + PageSize - 1) / PageSize);
        var page = Math.Clamp(criteria.Page, 1, pages);
        var shown = matching.Skip((page - 1) * PageSize).Take(PageSize).ToList();
        var attention = all.Where(s => s.Source.NeedsAttention).OrderByDescending(s => s.Source.AttentionSince).ToList();

        // Only the runs of the sources shown, so that a page costs the same however many runs the catalog holds (L2-060).
        var recent = await RecentAsync([.. shown.Select(s => s.Facts.Source.Id).Concat(attention.Select(s => s.Source.Id)).Distinct()], cancellationToken);
        IReadOnlyDictionary<string, int>? filterCounts = null;
        if (matching.Count == 0 && (criteria.Filters.Count > 0 || criteria.RangesInUse.Any()))
        {
            filterCounts = criteria.Filters.Keys.Concat(criteria.RangesInUse)
                .ToDictionary(key => key, key => all.Count(s => Passes(s, criteria.Only(key), then)));
        }

        return new SourcePage(
            counts,
            matching.Count,
            page,
            pages,
            [.. shown.Select(s => Line(s.Facts, recent, s.MatchedIn))],
            [.. attention.Select(s => Line(s, recent, []))],
            Choices(all),
            criteria.Search.Plain,
            filterCounts);
    }

    /// <summary>Every source that matches the tab, filters and search, in the list's order: for a bulk action or an export.</summary>
    public async Task<IReadOnlyList<SourceFacts>> MatchAsync(SourceCriteria criteria, CancellationToken cancellationToken)
    {
        var all = await catalog.ReadAsync(cancellationToken);
        var then = await ScoresThenAsync(criteria, cancellationToken);
        return [.. Sorted(Searched(all.Where(s => Passes(s, criteria, then) && In(s.Source, criteria.Tab)), criteria.Search), criteria).Select(s => s.Facts)];
    }

    /// <summary>The groups of the sources that match, with a count, an average score and how many need attention (L2-067).</summary>
    public async Task<IReadOnlyList<SourceGroup>> GroupAsync(SourceCriteria criteria, string by, string? then, CancellationToken cancellationToken)
    {
        if (!SourceCriteria.GroupKeys.Contains(by) || (then is not null && (!SourceCriteria.GroupKeys.Contains(then) || then == by)))
        {
            throw new InvalidInputException($"Group by one of {string.Join(", ", SourceCriteria.GroupKeys)}, and then by another.");
        }

        var matching = await MatchAsync(criteria, cancellationToken);
        return Groups(matching, by, then);
    }

    private static List<SourceGroup> Groups(IReadOnlyList<SourceFacts> sources, string by, string? then) =>
        [.. sources
            .SelectMany(s => Keys(s, by).Select(value => (value, s)))
            .GroupBy(pair => pair.value, pair => pair.s)
            .Select(g =>
            {
                var members = g.ToList();
                var scored = members.Where(s => s.EffectiveScore is not null).ToList();
                return new SourceGroup(
                    by,
                    g.Key,
                    members[0].LabelOf(by, g.Key),
                    members.Count,
                    scored.Count == 0 ? null : (int)Math.Round(scored.Average(s => s.EffectiveScore!.Value), MidpointRounding.AwayFromZero),
                    members.Count(s => s.Source.NeedsAttention),
                    then is null ? null : Groups(members, then, null));
            })
            .OrderBy(g => g.Value is "none" or "unknown" or "" ? 1 : 0)
            .ThenBy(g => by == "rating" ? -g.Value.Length : 0)
            .ThenBy(g => by == "rating" ? g.Value : g.Label, by == "rating" ? Comparer<string>.Create((a, b) => string.CompareOrdinal(b, a)) : StringComparer.OrdinalIgnoreCase)];

    /// <summary>A source in no topic, tag or collection is in a group of its own, "none".</summary>
    private static IEnumerable<string> Keys(SourceFacts source, string by)
    {
        var values = source.ValuesOf(by).ToList();
        return values.Count == 0 ? ["none"] : values;
    }

    public async Task<SourceOverview> OverviewAsync(DateTimeOffset? since, CancellationToken cancellationToken)
    {
        var all = await catalog.ReadAsync(cancellationToken);
        var bands = new int[5];
        foreach (var score in all.Select(s => s.EffectiveScore).OfType<int>())
        {
            bands[Math.Min(score / 20, 4)]++;
        }

        SourceChanges? changes = null;
        if (since is { } last)
        {
            var then = await catalog.ScoresAtAsync(last, cancellationToken);
            changes = new SourceChanges(
                all.Count(s => ChangedSince(s, "found", last, then)),
                all.Count(s => ChangedSince(s, "attention", last, then)),
                all.Count(s => ChangedSince(s, "recovered", last, then)),
                all.Count(s => ChangedSince(s, "scoreMoved", last, then)));
        }

        return new SourceOverview(
            all.Count,
            all.Count(s => s.Health == SourceHealthState.Working),
            all.Count(s => s.Health is SourceHealthState.Failing or SourceHealthState.Attention),
            all.Count(s => s.Source.State == SourceState.Proposed),
            all.Count(s => s.Health == SourceHealthState.NeverRun),
            all.Count(s => s.Source.Visibility == Visibility.Public),
            all.Count(s => s.Source.Visibility == Visibility.Private),
            all.Count(s => s.Source.Visibility == Visibility.Unknown),
            bands,
            all.Count(s => s.EffectiveScore is null),
            changes);
    }

    /// <summary>The sources to troubleshoot: those needing attention, failing longest first, then those flagged, leaving out the snoozed (L2-072).</summary>
    public async Task<IReadOnlyList<SourceLine>> TroubleshootAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var all = await catalog.ReadAsync(cancellationToken);
        var queue = all.Where(s => (s.Source.NeedsAttention || s.Source.Troubleshooting) && !(s.Source.SnoozedUntil > now))
            .OrderBy(s => s.Source.NeedsAttention ? 0 : 1)
            .ThenBy(s => s.Source.AttentionSince)
            .ThenBy(s => s.Source.Number)
            .ToList();
        var recent = await RecentAsync([.. queue.Select(s => s.Source.Id)], cancellationToken);
        return [.. queue.Select(s => Line(s, recent, []))];
    }

    /// <summary>Sets of sources, not rejected, that share a domain (L2-075).</summary>
    public async Task<IReadOnlyList<DuplicateSet>> DuplicatesAsync(CancellationToken cancellationToken)
    {
        var all = await catalog.ReadAsync(cancellationToken);
        return [.. all.Where(s => s.Source.State != SourceState.Rejected)
            .GroupBy(s => s.Domain)
            .Where(g => g.Count() > 1)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new DuplicateSet(g.Key, [.. g.OrderByDescending(s => s.EffectiveScore ?? -1).ThenBy(s => s.Source.Number)
                .Select(s => new SourceNeighbour(s.Source.Id, s.Source.Name, s.Source.State, s.EffectiveScore))]))];
    }

    /// <summary>The sources that match, for a file to share. Private ones are left out unless asked, and notes always (L2-074).</summary>
    public async Task<SourceExport> ExportAsync(SourceCriteria criteria, IReadOnlyList<string>? ids, bool includePrivate, CancellationToken cancellationToken)
    {
        var matching = ids is { Count: > 0 }
            ? [.. (await catalog.ReadAsync(cancellationToken)).Where(s => ids.Contains(s.Source.Id))]
            : await MatchAsync(criteria, cancellationToken);
        var shared = matching.Where(s => includePrivate || s.Source.Visibility != Visibility.Private).ToList();
        return new SourceExport(
            clock.GetUtcNow(),
            matching.Count - shared.Count,
            [.. shared.Select(s => new ExportedSource(
                s.Source.Id, s.Source.Name, s.Source.EntryUrl, s.Source.Type, s.Source.State, s.Source.Visibility,
                [.. s.Source.Topics.Select(t => t.Slug)], s.Source.Categories, s.Source.Tags, s.EffectiveScore, s.Source.TermsUrl, s.Source.Terms))]);
    }

    /// <summary>How many sources a saved or built-in view holds.</summary>
    public async Task<int> CountAsync(SourceCriteria criteria, CancellationToken cancellationToken) =>
        (await MatchAsync(criteria, cancellationToken)).Count;

    private static SourceChoices Choices(IReadOnlyList<SourceFacts> all) => new(
        [.. all.Select(s => s.Source.Type).Distinct().Order()],
        [.. all.SelectMany(s => s.Source.Topics).DistinctBy(t => t.Slug).OrderBy(t => t.Slug, StringComparer.Ordinal).Select(t => new TopicChoice(t.Slug, t.Name))],
        [.. all.SelectMany(s => s.Source.Categories).Distinct().Order(StringComparer.Ordinal)],
        [.. all.SelectMany(s => s.Source.Tags).Distinct().Order(StringComparer.Ordinal)],
        [.. all.SelectMany(s => s.Collections).DistinctBy(c => c.Id).OrderBy(c => c.Position).Select(c => new CollectionChoice(c.Id, c.Name))]);

    public async Task<SourceDetails> FindAsync(string id, CancellationToken cancellationToken)
    {
        var all = await catalog.ReadAsync(cancellationToken);
        var facts = all.FirstOrDefault(s => s.Source.Id == id) ?? throw new SourceNotFoundException();
        var source = facts.Source;
        var history = await runs.ListAsync(new RunFilter { SourceId = source.Id, Limit = int.MaxValue }, cancellationToken);
        var recent = await RecentAsync([source.Id], cancellationToken);
        var lastGood = history.FirstOrDefault(r => r.Result == RunResult.Succeeded);
        return new SourceDetails(
            Line(facts with { LastResult = history.FirstOrDefault()?.Result }, recent, []),
            source.Description, source.Reason, source.Access, source.ApiKey?.Name,
            source.ApprovedAt, source.ApprovedBy, source.ApprovalRules, source.WaitsBecause,
            source.RejectedAt, source.RejectedReason, source.RetiredAt, source.AttentionSince,
            source.AdapterTestedAt, source.TermsUrl, source.Terms, source.TermsQuote, source.RobotsVerdict,
            source.RateLimit, source.SampledAt, source.Sample, source.SampleNote,
            [.. history.Take(10).Select(Run)],
            history.Count,
            history.Where(r => r.Result == RunResult.Succeeded).Sum(r => r.Count),
            lastGood is null ? null : Run(lastGood),
            facts.Score,
            facts.Runs?.Recent ?? RunStats.None,
            source.ScoreReason,
            source.Note,
            source.NoteChangedAt,
            source.TroubleshootingLog,
            source.SnoozedUntil,
            source.RecoveredAt,
            [.. facts.Collections.Select(c => new CollectionChoice(c.Id, c.Name))],
            [.. all.Where(s => s.Domain == facts.Domain && s.Source.Id != id)
                .Select(s => new SourceNeighbour(s.Source.Id, s.Source.Name, s.Source.State, s.EffectiveScore))]);
    }

    /// <summary>Whether a source changed in that way since the last visit; the overview counts by the same rule (L2-073).</summary>
    private static bool ChangedSince(SourceFacts s, string change, DateTimeOffset since, IReadOnlyDictionary<string, int>? scoresThen) => change switch
    {
        "found" => s.Source.FoundAt > since,
        "attention" => s.Source.AttentionSince > since,
        "recovered" => s.Source.RecoveredAt > since && !s.Source.NeedsAttention,
        "scoreMoved" => s.Score is { } now && scoresThen is not null && scoresThen.TryGetValue(s.Source.Id, out var before) && Math.Abs(now.Total - before) >= 20,
        _ => false,
    };

    /// <summary>The scores as they stood at the time asked, only when the criteria ask for the scores that moved.</summary>
    private async Task<IReadOnlyDictionary<string, int>?> ScoresThenAsync(SourceCriteria criteria, CancellationToken cancellationToken) =>
        criteria is { Changed: "scoreMoved", Since: { } since } ? await catalog.ScoresAtAsync(since, cancellationToken) : null;

    /// <summary>Whether a source passes every filter and range (L2-066).</summary>
    private static bool Passes(SourceFacts source, SourceCriteria criteria, IReadOnlyDictionary<string, int>? scoresThen)
    {
        if (criteria is { Changed: { } change, Since: { } since } && !ChangedSince(source, change, since, scoresThen))
        {
            return false;
        }

        foreach (var (key, values) in criteria.Filters)
        {
            // A tag is found whatever its capitals (L2-063): the criteria hold its lookup name.
            var has = source.ValuesOf(key).Select(v => key == "tag" ? Fonti.Domain.Tags.Tag.LookupOf(v) : v).ToHashSet(StringComparer.Ordinal);
            var wanted = values.Where(v => !v.Not).ToList();
            if ((wanted.Count > 0 && !wanted.Any(v => has.Contains(v.Value))) || values.Any(v => v.Not && has.Contains(v.Value)))
            {
                return false;
            }
        }

        var score = source.EffectiveScore;
        return (criteria.ScoreMin is not { } min || score >= min)
            && (criteria.ScoreMax is not { } max || score <= max)
            && (criteria.FoundFrom is not { } foundFrom || source.Source.FoundAt >= foundFrom)
            && (criteria.FoundTo is not { } foundTo || source.Source.FoundAt <= foundTo)
            && (criteria.RanFrom is not { } ranFrom || source.Source.LastRunAt >= ranFrom)
            && (criteria.RanTo is not { } ranTo || source.Source.LastRunAt <= ranTo);
    }

    private static IEnumerable<(SourceFacts Facts, IReadOnlyList<string> MatchedIn)> Searched(IEnumerable<SourceFacts> sources, SourceSearch search)
    {
        foreach (var source in sources)
        {
            if (search.IsEmpty)
            {
                yield return (source, []);
                continue;
            }

            var (matches, matchedIn) = search.Match(source.SearchIn);
            if (matches)
            {
                yield return (source, matchedIn);
            }
        }
    }

    /// <summary>By the sort chosen, sources with no value last either way, then by name; with none, in the order they were found, or a collection's own order.</summary>
    private static IEnumerable<(SourceFacts Facts, IReadOnlyList<string> MatchedIn)> Sorted(
        IEnumerable<(SourceFacts Facts, IReadOnlyList<string> MatchedIn)> sources, SourceCriteria criteria)
    {
        if (criteria.OrderedBy is { } collection)
        {
            return sources.OrderBy(s => s.Facts.Collections.First(c => c.Id == collection).SourceIds.ToList().IndexOf(s.Facts.Source.Id));
        }

        Func<SourceFacts, IComparable?> key = criteria.Sort switch
        {
            "score" => s => s.EffectiveScore,
            "rating" => s => s.Source.Rating,
            "found" => s => s.Source.FoundAt,
            "ran" => s => s.Source.LastRunAt,
            "failures" => s => s.Source.FailuresInARow,
            "events" => s => s.Runs?.EventsWritten ?? 0,
            "name" => s => s.Source.Name,
            _ => s => s.Source.Number,
        };
        var byName = StringComparer.OrdinalIgnoreCase;
        var ordered = sources.OrderBy(s => key(s.Facts) is null ? 1 : 0);
        ordered = criteria.Sort == "name"
            ? (criteria.Descending ? ordered.ThenByDescending(s => s.Facts.Source.Name, byName) : ordered.ThenBy(s => s.Facts.Source.Name, byName))
            : (criteria.Descending ? ordered.ThenByDescending(s => key(s.Facts)) : ordered.ThenBy(s => key(s.Facts))).ThenBy(s => s.Facts.Source.Name, byName);
        return ordered.ThenBy(s => s.Facts.Source.Number);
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

    private SourceLine Line(SourceFacts facts, ILookup<string, Run> recent, IReadOnlyList<string> matchedIn)
    {
        var source = facts.Source;
        var runs = recent[source.Id].ToList();
        var last = runs.FirstOrDefault();
        var finished = runs.Where(r => r.Result is not (RunResult.Running or RunResult.Queued or RunResult.Cancelled)).ToList();
        int? health = finished.Count == 0
            ? null
            : (int)Math.Round(100.0 * finished.Count(r => r.Result is RunResult.Succeeded or RunResult.NothingNew) / finished.Count);
        return new SourceLine(
            source.Id, source.Name, source.EntryUrl, source.Type, source.State, source.Attention, source.FailuresInARow,
            source.EveryMinutes, source.NextRunAt, source.LastRunAt, last?.Result ?? facts.LastResult, last?.Count, last?.Error,
            health, [.. source.Topics.Select(t => t.Name)], source.Adapter, queue.IsQueued(source.Id),
            facts.EffectiveScore, source.ScoreSetTo is not null, source.Favourite, source.Rating, source.Tags, source.Visibility, source.Troubleshooting,
            facts.Health, facts.Domain, source.FoundAt, source.AttentionSince, facts.Runs?.EventsWritten ?? 0, source.Access, matchedIn);
    }

    private static SourceRun Run(Run run) =>
        new(run.Id, run.Result, run.StartedAt, run.EndedAt, run.Count, run.LeftOut.Values.Sum(), run.Error);
}

/// <param name="Key">The field it groups by.</param>
/// <param name="Value">As a filter takes it, such as "approved" or "col_2".</param>
/// <param name="AverageScore">Of its scored sources, or null if none is scored.</param>
/// <param name="Attention">How many of its sources need attention.</param>
/// <param name="Groups">The groups inside it, for a second grouping.</param>
public sealed record SourceGroup(string Key, string Value, string Label, int Count, int? AverageScore, int Attention, IReadOnlyList<SourceGroup>? Groups);

/// <summary>The catalog at a glance (L2-073).</summary>
/// <param name="ScoreBands">How many scored sources fall in 0–19, 20–39, 40–59, 60–79 and 80–100.</param>
public sealed record SourceOverview(
    int Total, int Working, int Failing, int AwaitingReview, int NeverRun, int Public, int Private, int UnknownVisibility,
    IReadOnlyList<int> ScoreBands, int Unscored, SourceChanges? Changes);

/// <summary>What changed since the owner's last visit (L2-073).</summary>
public sealed record SourceChanges(int Found, int StartedNeedingAttention, int Recovered, int ScoreMoved);

public sealed record DuplicateSet(string Domain, IReadOnlyList<SourceNeighbour> Sources);

/// <summary>A file of sources to share: no notes and no secrets (L2-074).</summary>
/// <param name="LeftOut">Private sources left out.</param>
public sealed record SourceExport(DateTimeOffset ExportedAt, int LeftOut, IReadOnlyList<ExportedSource> Sources);

public sealed record ExportedSource(
    string Id, string Name, Uri Url, SourceType Type, SourceState State, Visibility Visibility,
    IReadOnlyList<string> Topics, IReadOnlyList<string> Categories, IReadOnlyList<string> Tags, int? Score, Uri? TermsUrl, TermsVerdict? Terms);
