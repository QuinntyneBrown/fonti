using System.Text.Json;
using Fonti.Application.Sources;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Keeps sources and their topics in the catalog. A source's tags are assignments of shared tags
/// (L2-077): they are read into each source, and written only for a source whose tags a change altered,
/// so that a job that saves a source never undoes what the owner tagged meanwhile (L2-063).
/// </summary>
public sealed class CatalogSourceStore(IDbContextFactory<CatalogContext> catalogs, TimeProvider? clock = null) : ISourceStore
{
    private const int Attempts = 5;

    public async Task<SavedSource> SaveAsync(Source found, Topic topic, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await TrySaveAsync(found, topic, cancellationToken);
            }
            catch (DbUpdateException) when (attempt < Attempts)
            {
                // Most likely another run added the same source, topic or link first. Read again and use it.
            }
        }
    }

    public async Task<Source?> FindAsync(string id, CancellationToken cancellationToken)
    {
        if (Source.NumberIn(id) is not { } number)
        {
            return null;
        }

        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var source = await catalog.Sources.AsNoTracking().Include(s => s.Topics).SingleOrDefaultAsync(s => s.Number == number, cancellationToken);
        if (source is not null)
        {
            await ReadTagsAsync(catalog, [source], cancellationToken);
        }

        return source;
    }

    public async Task<SourceMemory> MemoryAsync(string id, CancellationToken cancellationToken)
    {
        if (Source.NumberIn(id) is not { } number)
        {
            return SourceMemory.None;
        }

        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.SourceMemories.AsNoTracking().SingleOrDefaultAsync(m => m.SourceNumber == number, cancellationToken) is { } row
            ? new SourceMemory(
                row.Cursor,
                JsonSerializer.Deserialize<Dictionary<string, PageVersion>>(row.Versions)!,
                JsonSerializer.Deserialize<Dictionary<string, string>>(row.Fingerprints)!)
            : SourceMemory.None;
    }

    public async Task RememberAsync(string id, SourceMemory memory, CancellationToken cancellationToken)
    {
        var number = Source.NumberIn(id) ?? throw new SourceNotFoundException();
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        if (await catalog.SourceMemories.SingleOrDefaultAsync(m => m.SourceNumber == number, cancellationToken) is not { } row)
        {
            catalog.SourceMemories.Add(row = new SourceMemoryRow { SourceNumber = number });
        }

        row.Cursor = memory.Cursor;
        row.Versions = JsonSerializer.Serialize(memory.Versions);
        row.Fingerprints = JsonSerializer.Serialize(memory.Fingerprints);
        await catalog.SaveChangesAsync(cancellationToken);
    }

    public async Task<Source?> ChangeAsync(string id, Action<Source> change, CancellationToken cancellationToken)
    {
        if (Source.NumberIn(id) is not { } number)
        {
            return null;
        }

        for (var attempt = 1; ; attempt++)
        {
            await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
            if (await catalog.Sources.Include(s => s.Topics).SingleOrDefaultAsync(s => s.Number == number, cancellationToken) is not { } source)
            {
                return null;
            }

            await ReadTagsAsync(catalog, [source], cancellationToken);
            var tags = source.Tags;
            change(source);
            try
            {
                await WriteTagsAsync(catalog, [(source, tags)], cancellationToken);
                await catalog.SaveChangesAsync(cancellationToken);
                return source;
            }
            catch (DbUpdateException) when (attempt < Attempts)
            {
                // Another run changed its state first, or added the same tag. Read it again and decide on that.
            }
        }
    }

    public async Task<IReadOnlyDictionary<string, string>> ChangeManyAsync(
        IReadOnlyList<string> ids, Func<Source, string?> change, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<string, string>();
        }

        var numbers = ids.Select(Source.NumberIn).OfType<int>().Distinct().ToList();
        for (var attempt = 1; ; attempt++)
        {
            await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
            var found = await catalog.Sources.Where(s => numbers.Contains(s.Number)).ToListAsync(cancellationToken);
            var present = found.Select(s => s.Id).ToHashSet();
            var refused = ids.Distinct().Where(id => !present.Contains(id)).ToDictionary(id => id, _ => "No source with that ID.");
            await ReadTagsAsync(catalog, found, cancellationToken);
            var tags = found.Select(s => (Source: s, Before: s.Tags)).ToList();
            foreach (var source in found)
            {
                // A refusal changes nothing, except what the rules keep on purpose, such as a terms verdict.
                if (change(source) is { } reason)
                {
                    refused[source.Id] = reason;
                }
            }

            try
            {
                await WriteTagsAsync(catalog, tags, cancellationToken);
                await catalog.SaveChangesAsync(cancellationToken);
                return refused;
            }
            catch (DbUpdateException) when (attempt < Attempts)
            {
                // A job changed one of them first, or the same tag was added twice. Read them again and decide on that.
            }
        }
    }

    public async Task<IReadOnlyList<SourceSummary>> ListAsync(SourceFilter filter, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var sources = catalog.Sources.AsNoTracking().Include(s => s.Topics).AsQueryable();
        if (filter.Topic is { } topic)
        {
            sources = sources.Where(s => s.Topics.Any(t => t.Slug == topic));
        }

        if (filter.State is { } state)
        {
            sources = sources.Where(s => s.State == state);
        }

        if (filter.Type is { } type)
        {
            sources = sources.Where(s => s.Type == type);
        }

        if (filter.NeedsAttention)
        {
            sources = sources.Where(s => s.Attention != null);
        }

        var found = await sources.OrderBy(s => s.Number).ToListAsync(cancellationToken);
        await ReadTagsAsync(catalog, found, cancellationToken, all: filter.IsEmpty);
        var lastRuns = catalog.Runs.Where(r => r.SourceId != null).GroupBy(r => r.SourceId).Select(g => g.Max(r => r.Number));
        var results = await catalog.Runs.Where(r => lastRuns.Contains(r.Number))
            .ToDictionaryAsync(r => r.SourceId!, r => r.Result, cancellationToken);
        return [.. found.Select(s => new SourceSummary(s, results.TryGetValue(s.Id, out var result) ? result : null))];
    }

    public async Task<IReadOnlyList<Source>> ListApprovedAsync(string? topic, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var approved = catalog.Sources.Include(s => s.Topics).Where(s => s.State == SourceState.Approved);
        if (topic is not null)
        {
            approved = approved.Where(s => s.Topics.Any(t => t.Slug == topic));
        }

        var found = await approved.OrderBy(s => s.Number).AsNoTracking().ToListAsync(cancellationToken);
        await ReadTagsAsync(catalog, found, cancellationToken);
        return found;
    }

    public async Task<IReadOnlyList<TopicSummary>> ListTopicsAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var topics = await catalog.Topics.AsNoTracking().OrderBy(t => t.Slug).ToListAsync(cancellationToken);
        var counts = await catalog.Sources.SelectMany(s => s.Topics, (s, t) => new { t.Slug, s.State })
            .GroupBy(link => new { link.Slug, link.State })
            .Select(g => new { g.Key.Slug, g.Key.State, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return [.. topics.Select(t => new TopicSummary(t, counts.Where(c => c.Slug == t.Slug).ToDictionary(c => c.State, c => c.Count)))];
    }

    private async Task<SavedSource> TrySaveAsync(Source found, Topic topic, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var saved = await catalog.Sources.Include(s => s.Topics).SingleOrDefaultAsync(s => s.CanonicalUrl == found.CanonicalUrl, cancellationToken);
        var topicExists = await catalog.Topics.AnyAsync(t => t.Slug == topic.Slug, cancellationToken);
        var source = saved ?? found;

        // After a lost race, the source found is in the topic already.
        source.AddTo(topic);
        if (saved is null)
        {
            catalog.Sources.Add(found);
        }

        foreach (var added in catalog.ChangeTracker.Entries<Topic>().Where(t => t.State == EntityState.Added && topicExists))
        {
            added.State = EntityState.Unchanged;
        }

        await catalog.SaveChangesAsync(cancellationToken);
        if (saved is not null)
        {
            await ReadTagsAsync(catalog, [saved], cancellationToken);
        }

        return new SavedSource(source, saved is null);
    }

    /// <summary>Gives each source the names of the tags assigned to it, in order.</summary>
    /// <param name="all">The sources are every source, so every assignment is read without naming them.</param>
    private static async Task ReadTagsAsync(CatalogContext catalog, IReadOnlyList<Source> sources, CancellationToken cancellationToken, bool all = false)
    {
        if (sources.Count == 0)
        {
            return;
        }

        var names = await TagRows.NamesAsync(catalog, RecordKind.Source, all ? null : [.. sources.Select(s => s.Id)], cancellationToken);
        foreach (var source in sources)
        {
            Show(source, [.. names[source.Id]]);
        }
    }

    private static void Show(Source source, IReadOnlyList<string> tags) => source.Restore(source.Marks with { Tags = tags }, MarkField.Tags);

    /// <summary>Writes the assignments of the sources whose tags are not what they were before the change, and no others.</summary>
    private async Task WriteTagsAsync(CatalogContext catalog, IReadOnlyList<(Source Source, IReadOnlyList<string> Before)> changes, CancellationToken cancellationToken)
    {
        var changed = changes.Where(c => !c.Before.SequenceEqual(c.Source.Tags)).ToDictionary(c => c.Source.Id, c => c.Source.Tags);
        if (changed.Count == 0)
        {
            return;
        }

        var shown = await TagRows.SetAsync(catalog, RecordKind.Source, changed, (clock ?? TimeProvider.System).GetUtcNow(), cancellationToken);
        foreach (var (source, _) in changes.Where(c => shown.ContainsKey(c.Source.Id)))
        {
            Show(source, shown[source.Id]);
        }
    }
}
