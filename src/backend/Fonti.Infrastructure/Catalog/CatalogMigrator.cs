using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Brings the catalog to the current schema before anything else runs. SQLite commits each
/// migration on its own, so the catalog is copied first and put back if any of them fails (L2-005).
/// Then it runs the upgrades, which change what the catalog holds, such as tags (L2-077).
/// </summary>
public sealed class CatalogMigrator(ICatalogDatabase database, IEnumerable<ICatalogUpgrade>? upgrades = null)
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        try
        {
            var applied = await database.OpenAsync(cancellationToken);
            await MigrateAsync(applied, cancellationToken);
        }
        catch (DbException failure)
        {
            throw new CatalogException($"The catalog {database.Location} could not be opened: {failure.Message}", failure);
        }
        finally
        {
            await database.CloseAsync();
        }
    }

    private async Task MigrateAsync(IReadOnlyList<string> applied, CancellationToken cancellationToken)
    {
        var known = database.KnownMigrations;
        if (applied.Except(known).Any())
        {
            throw new CatalogException($"The catalog {database.Location} was made by a newer version of Fonti. Update Fonti to open it.");
        }

        var behind = applied.Count != known.Count;
        if (behind)
        {
            await database.BackUpAsync(cancellationToken);
        }

        try
        {
            if (behind)
            {
                await database.MigrateAsync(cancellationToken);
            }

            foreach (var upgrade in upgrades ?? [])
            {
                await upgrade.RunAsync(cancellationToken);
            }
        }
        catch (Exception failure) when (failure is DbException or DbUpdateException or InvalidOperationException or OperationCanceledException)
        {
            // An upgrade saves once or not at all, so only a catalog that was migrated has anything to put back.
            if (behind)
            {
                database.Restore();
            }

            if (failure is OperationCanceledException)
            {
                throw;
            }

            throw new CatalogException(
                $"The catalog {database.Location} could not be updated and was left unchanged: {failure.Message}", failure);
        }
    }
}
