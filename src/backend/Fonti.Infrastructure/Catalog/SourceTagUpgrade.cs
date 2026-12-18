using System.Text.Json;
using Fonti.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>A change to what a catalog holds that a migration cannot make, run each time the catalog is opened.</summary>
public interface ICatalogUpgrade
{
    /// <summary>Makes the change if the catalog still needs it. Running it again changes nothing.</summary>
    Task RunAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Turns the tag names that each source kept before shared tags into tags and assignments, in the
/// same order, in one save (L2-077). Who made those tags is the owner; when is not known.
/// </summary>
public sealed class SourceTagUpgrade(IDbContextFactory<CatalogContext> catalogs) : ICatalogUpgrade
{
    private const string None = "[]";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var sources = await catalog.Sources
            .Where(s => EF.Property<string>(s, CatalogContext.LegacyTags) != None)
            .ToListAsync(cancellationToken);
        if (sources.Count == 0)
        {
            return;
        }

        var held = await TagRows.NamesAsync(catalog, RecordKind.Source, [.. sources.Select(s => s.Id)], cancellationToken);
        var names = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var source in sources)
        {
            var legacy = catalog.Entry(source).Property<string>(CatalogContext.LegacyTags);
            var before = JsonSerializer.Deserialize<List<string>>(legacy.CurrentValue ?? None) ?? [];
            legacy.CurrentValue = None;
            if (before.Count > 0)
            {
                // A source has names from before or assignments, never both. If one ever does, it keeps both.
                names[source.Id] = [.. held[source.Id], .. before];
            }
        }

        await TagRows.SetAsync(catalog, RecordKind.Source, names, now: null, cancellationToken);
        await catalog.SaveChangesAsync(cancellationToken);
    }
}
