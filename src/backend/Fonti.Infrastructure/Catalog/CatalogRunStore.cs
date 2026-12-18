using Fonti.Application.Runs;
using Fonti.Domain.Runs;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps run records in the catalog.</summary>
public sealed class CatalogRunStore(IDbContextFactory<CatalogContext> catalogs) : IRunStore
{
    public async Task AddAsync(Run run, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        catalog.Runs.Add(run);
        await catalog.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Run run, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        catalog.Runs.Update(run);
        await catalog.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Run>> ListAsync(RunFilter filter, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var runs = Where(catalog.Runs.AsNoTracking(), filter);
        if (filter.Results is { } results)
        {
            runs = runs.Where(r => results.Contains(r.Result));
        }

        return await runs.OrderByDescending(r => r.StartedAt).ThenByDescending(r => r.Number)
            .Skip(filter.Skip).Take(filter.Limit).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<RunResult, int>> CountAsync(RunFilter filter, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var counts = await Where(catalog.Runs.AsNoTracking(), filter)
            .GroupBy(r => r.Result).Select(g => new { Result = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        return counts.ToDictionary(c => c.Result, c => c.Count);
    }

    public async Task<Run?> FindAsync(string id, CancellationToken cancellationToken)
    {
        if (!id.StartsWith("run_", StringComparison.Ordinal) || !int.TryParse(id.AsSpan(4), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.Runs.AsNoTracking().FirstOrDefaultAsync(r => r.Number == number, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, SourceRunFacts>> FactsAsync(DateTimeOffset since, DateTimeOffset until, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var recent = await catalog.Runs.AsNoTracking()
            .Where(r => r.Kind == RunKind.Job && r.SourceId != null && r.StartedAt >= since && r.StartedAt <= until)
            .Select(r => new { r.SourceId, r.Number, r.Result, r.Count, r.LeftOut, r.StartedAt, r.Error })
            .ToListAsync(cancellationToken);
        var written = await catalog.Runs.AsNoTracking()
            .Where(r => r.Kind == RunKind.Job && r.SourceId != null && r.Result == RunResult.Succeeded && r.StartedAt <= until)
            .GroupBy(r => r.SourceId!)
            .Select(g => new { Source = g.Key, Events = g.Sum(r => r.Count) })
            .ToDictionaryAsync(g => g.Source, g => g.Events, cancellationToken);
        var facts = new Dictionary<string, SourceRunFacts>();
        foreach (var runs in recent.GroupBy(r => r.SourceId!))
        {
            var finished = runs.Where(r => r.Result is not (RunResult.Running or RunResult.Queued or RunResult.Cancelled)).ToList();
            var worked = finished.Where(r => r.Result is RunResult.Succeeded or RunResult.NothingNew).ToList();
            var withEvents = worked.Where(r => r.Count > 0).ToList();
            var latest = runs.MaxBy(r => r.Number)!;
            facts[runs.Key] = new SourceRunFacts(
                new Fonti.Domain.Sources.RunStats(
                    finished.Count,
                    worked.Count,
                    worked.Sum(r => r.Count + r.LeftOut.Values.Sum()),
                    worked.Sum(r => r.Count),
                    withEvents.Count,
                    withEvents.Count == 0 ? null : withEvents.Max(r => r.StartedAt)),
                written.GetValueOrDefault(runs.Key),
                latest.Result == RunResult.Failed ? latest.Error : null);
        }

        foreach (var (source, events) in written.Where(w => !facts.ContainsKey(w.Key)))
        {
            facts[source] = new SourceRunFacts(Fonti.Domain.Sources.RunStats.None, events, null);
        }

        return facts;
    }

    public async Task<(int Newest, int Ended)> VersionAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var newest = await catalog.Runs.MaxAsync(r => (int?)r.Number, cancellationToken) ?? 0;
        var ended = await catalog.Runs.CountAsync(r => r.EndedAt != null, cancellationToken);
        return (newest, ended);
    }

    /// <summary>Every condition but the results, which counting groups by.</summary>
    private static IQueryable<Run> Where(IQueryable<Run> runs, RunFilter filter)
    {
        if (filter.SourceId is { } source)
        {
            runs = runs.Where(r => r.SourceId == source);
        }

        if (filter.SourceIds is { } sources)
        {
            runs = runs.Where(r => r.SourceId != null && sources.Contains(r.SourceId));
        }

        if (filter.FailedOnly)
        {
            runs = runs.Where(r => r.Result == RunResult.Failed);
        }

        if (filter.StartedSince is { } since)
        {
            runs = runs.Where(r => r.StartedAt >= since);
        }

        if (filter.Kind is { } kind)
        {
            runs = runs.Where(r => r.Kind == kind);
        }

        return runs;
    }
}
