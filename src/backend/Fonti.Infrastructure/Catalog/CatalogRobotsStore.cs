using Fonti.Infrastructure.Http;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps robots.txt files in the catalog, so that separate runs share them.</summary>
public sealed class CatalogRobotsStore(IDbContextFactory<CatalogContext> catalogs) : IRobotsStore
{
    public async Task<RobotsFile?> FindAsync(string origin, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.RobotsFiles.AsNoTracking().SingleOrDefaultAsync(f => f.Origin == origin, cancellationToken);
    }

    public async Task SaveAsync(RobotsFile file, CancellationToken cancellationToken)
    {
        // One statement, because another run may save the same host's file at the same moment.
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        await catalog.Database.ExecuteSqlAsync(
            $"INSERT OR REPLACE INTO RobotsFiles (Origin, Text, FetchedAt) VALUES ({file.Origin}, {file.Text}, {file.FetchedAt.ToUnixTimeSeconds()})",
            cancellationToken);
    }
}
