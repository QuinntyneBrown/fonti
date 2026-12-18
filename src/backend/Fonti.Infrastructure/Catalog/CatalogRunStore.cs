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
