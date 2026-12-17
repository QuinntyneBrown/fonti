using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// Brings the catalog to the current schema before anything else runs. SQLite commits each
/// migration on its own, so the catalog is copied first and put back if any of them fails (L2-005).
/// </summary>
public sealed class CatalogMigrator(DbContext catalog)
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)catalog.Database.GetDbConnection();
        try
        {
            await catalog.Database.OpenConnectionAsync(cancellationToken);
            await MigrateAsync(connection, cancellationToken);
        }
        catch (SqliteException failure)
        {
            throw new CatalogException($"The catalog {connection.DataSource} could not be opened: {failure.Message}", failure);
        }
        finally
        {
            await catalog.Database.CloseConnectionAsync();
        }
    }

    private async Task MigrateAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        var known = catalog.Database.GetMigrations().ToList();
        var applied = (await catalog.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        if (applied.Except(known).Any())
        {
            throw new CatalogException($"The catalog {connection.DataSource} was made by a newer version of Fonti. Update Fonti to open it.");
        }

        if (applied.Count == known.Count)
        {
            return;
        }

        await using var copy = new SqliteConnection("Data Source=:memory:");
        await copy.OpenAsync(cancellationToken);
        connection.BackupDatabase(copy);
        try
        {
            await catalog.Database.MigrateAsync(cancellationToken);
        }
        catch (Exception failure) when (failure is DbException or InvalidOperationException or OperationCanceledException)
        {
            copy.BackupDatabase(connection);
            if (failure is OperationCanceledException)
            {
                throw;
            }

            throw new CatalogException(
                $"The catalog {connection.DataSource} could not be updated and was left unchanged: {failure.Message}", failure);
        }
    }
}
