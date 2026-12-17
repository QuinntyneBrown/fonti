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
        var runs = catalog.Runs.AsNoTracking();
        if (filter.SourceId is { } source)
        {
            runs = runs.Where(r => r.SourceId == source);
        }

        if (filter.FailedOnly)
        {
            runs = runs.Where(r => r.Result == RunResult.Failed);
        }

        return await runs.OrderByDescending(r => r.StartedAt).ThenByDescending(r => r.Number).Take(filter.Limit).ToListAsync(cancellationToken);
    }
}
