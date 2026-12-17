using Fonti.Application.Sources;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps sources in the catalog.</summary>
public sealed class CatalogSourceStore(IDbContextFactory<CatalogContext> catalogs) : ISourceStore
{
    public async Task<IReadOnlyDictionary<string, int>> CountByTopicAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.Sources.SelectMany(s => s.Topics).GroupBy(t => t.Slug)
            .Select(g => new { Slug = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Slug, g => g.Count, cancellationToken);
    }
}
