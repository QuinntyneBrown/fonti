using System.Data.Common;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Brings the catalog to the current schema before anything else runs. SQLite commits each
/// migration on its own, so the catalog is copied first and put back if any of them fails (L2-005).
/// </summary>
public sealed class CatalogMigrator(ICatalogDatabase database)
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

        if (applied.Count == known.Count)
        {
            return;
        }

        await database.BackUpAsync(cancellationToken);
        try
        {
            await database.MigrateAsync(cancellationToken);
        }
        catch (Exception failure) when (failure is DbException or InvalidOperationException or OperationCanceledException)
        {
            database.Restore();
            if (failure is OperationCanceledException)
            {
                throw;
            }

            throw new CatalogException(
                $"The catalog {database.Location} could not be updated and was left unchanged: {failure.Message}", failure);
        }
    }
}
