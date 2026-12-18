using System.Globalization;
using Fonti.Application.Runs;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>One source with what its runs and the owner's collections say about it, for lists, groups and actions.</summary>
public sealed record SourceFacts(Source Source, RunResult? LastResult, SourceRunFacts? Runs, QualityScore? Score, IReadOnlyList<Collection> Collections)
{
    /// <summary>The score the owner set, or else the computed one (L2-064).</summary>
    public int? EffectiveScore => Source.ScoreSetTo ?? Score?.Total;

    public SourceHealthState Health =>
        Source.NeedsAttention ? SourceHealthState.Attention
        : Source.LastRunAt is null ? SourceHealthState.NeverRun
        : Source.FailuresInARow > 0 ? SourceHealthState.Failing
        : SourceHealthState.Working;

    public string Domain => DomainOf(Source.EntryUrl);

    public static string DomainOf(Uri url)
    {
        var host = url.Host.ToLowerInvariant();
        return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
    }

    /// <summary>The source's values for a filter or a group key.</summary>
    public IEnumerable<string> ValuesOf(string key) => key switch
    {
        "state" => [SourceCriteria.NameOf(Source.State)],
        "type" => [SourceCriteria.NameOf(Source.Type)],
        "topic" => Source.Topics.Select(t => t.Slug),
        "category" => Source.Categories,
        "health" => [SourceCriteria.NameOf(Health)],
        "visibility" => [SourceCriteria.NameOf(Source.Visibility)],
        "access" => [SourceCriteria.NameOf(Source.Access)],
        "favourite" => [Source.Favourite ? "true" : "false"],
        "troubleshooting" => [Source.Troubleshooting ? "true" : "false"],
        "tag" => Source.Tags.Select(Fonti.Domain.Tags.Tag.LookupOf),
        "collection" => Collections.Select(c => c.Id),
        "rating" => [Source.Rating?.ToString(CultureInfo.InvariantCulture) ?? "none"],
        "domain" => [Domain],
        _ => [],
    };

    /// <summary>The text a search looks in, by field (L2-065).</summary>
    public IEnumerable<string> SearchIn(string field) => field switch
    {
        "name" => [Source.Name],
        "url" => [Source.EntryUrl.AbsoluteUri],
        "domain" => [Domain],
        "tag" => Source.Tags,
        "note" => Source.Note is { } note ? [note] : [],
        "error" => Runs?.LastError is { } error ? [error] : Source.Attention is { } attention ? [attention] : [],
        _ => [],
    };

    /// <summary>The label of one of its values for a group: a topic's or a collection's name, or the value itself.</summary>
    public string LabelOf(string key, string value) => key switch
    {
        "topic" => Source.Topics.FirstOrDefault(t => t.Slug == value)?.Name ?? value,
        "collection" => Collections.FirstOrDefault(c => c.Id == value)?.Name ?? value,
        "tag" => Source.Tags.FirstOrDefault(t => Fonti.Domain.Tags.Tag.LookupOf(t) == value) ?? value,
        _ => value,
    };
}

/// <summary>Reads every source with its facts, keeping the run facts until a run is added or ends (L2-076).</summary>
public sealed class SourceCatalog(
    ISourceStore sources, IRunStore runs, ICollectionStore collections, RunFactsCache cache, SourceSnapshot snapshot, ICatalogStamp stamp, TimeProvider clock)
{
    /// <summary>Every source with its facts, read again only when the catalog changed or a minute has passed (L2-076).</summary>
    public async Task<IReadOnlyList<SourceFacts>> ReadAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var version = await stamp.ReadAsync(cancellationToken);
        return await snapshot.ReadAsync(version, now, () => ReadAllAsync(now, cancellationToken), cancellationToken);
    }

    private async Task<IReadOnlyList<SourceFacts>> ReadAllAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var all = await sources.ListAsync(new SourceFilter(), cancellationToken);
        var facts = await cache.ReadAsync(runs, now, cancellationToken);
        var kept = await collections.ListAsync(cancellationToken);
        var membership = kept.SelectMany(c => c.SourceIds.Select(id => (id, c))).ToLookup(m => m.id, m => m.c);
        return [.. all.Select(s =>
        {
            var found = facts.GetValueOrDefault(s.Source.Id);
            return new SourceFacts(s.Source, s.LastRun, found, QualityScore.From(found?.Recent ?? RunStats.None, now), [.. membership[s.Source.Id]]);
        })];
    }

    /// <summary>Each source's score as it stood at a time in the past, for "what changed" (L2-073).</summary>
    public async Task<IReadOnlyDictionary<string, int>> ScoresAtAsync(DateTimeOffset at, CancellationToken cancellationToken)
    {
        var facts = await runs.FactsAsync(at - QualityScore.Window, at, cancellationToken);
        return facts.Select(f => (f.Key, Score: QualityScore.From(f.Value.Recent, at)))
            .Where(f => f.Score is not null)
            .ToDictionary(f => f.Key, f => f.Score!.Total);
    }
}

/// <summary>The last sources read, kept while the catalog's stamp stays the same and for at most a minute (L2-076).</summary>
public sealed class SourceSnapshot
{
    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim gate = new(1, 1);
    private long stamp = long.MinValue;
    private DateTimeOffset readAt;
    private IReadOnlyList<SourceFacts>? kept;

    public async Task<IReadOnlyList<SourceFacts>> ReadAsync(
        long current, DateTimeOffset now, Func<Task<IReadOnlyList<SourceFacts>>> read, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (kept is null || current != stamp || now - readAt > Longest || now < readAt)
            {
                kept = await read();
                stamp = current;
                readAt = now;
            }

            return kept;
        }
        finally
        {
            gate.Release();
        }
    }
}

/// <summary>The last facts read, kept until a run is added or ends, or a minute has passed (L2-076).</summary>
public sealed class RunFactsCache
{
    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim gate = new(1, 1);
    private (int Newest, int Ended) version = (-1, -1);
    private DateTimeOffset readAt;
    private IReadOnlyDictionary<string, SourceRunFacts> facts = new Dictionary<string, SourceRunFacts>();

    public async Task<IReadOnlyDictionary<string, SourceRunFacts>> ReadAsync(IRunStore runs, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var current = await runs.VersionAsync(cancellationToken);
            if (current != version || now - readAt > Longest || now < readAt)
            {
                facts = await runs.FactsAsync(now - QualityScore.Window, now, cancellationToken);
                version = current;
                readAt = now;
            }

            return facts;
        }
        finally
        {
            gate.Release();
        }
    }
}
