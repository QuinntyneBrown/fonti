using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// fonti.db. Tests do not cover this class, because they run no database, so it holds no decisions:
/// those belong in <see cref="CatalogMigrator"/>.
/// </summary>
public sealed class SqliteCatalogDatabase(CatalogContext catalog) : ICatalogDatabase
{
    private SqliteConnection? copy;

    public string Location => Connection.DataSource;

    public IReadOnlyList<string> KnownMigrations => catalog.Database.GetMigrations().ToList();

    private SqliteConnection Connection => (SqliteConnection)catalog.Database.GetDbConnection();

    public async Task<IReadOnlyList<string>> OpenAsync(CancellationToken cancellationToken)
    {
        await catalog.Database.OpenConnectionAsync(cancellationToken);
        return (await catalog.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
    }

    public async Task BackUpAsync(CancellationToken cancellationToken)
    {
        copy = new SqliteConnection("Data Source=:memory:");
        await copy.OpenAsync(cancellationToken);
        Connection.BackupDatabase(copy);
    }

    public Task MigrateAsync(CancellationToken cancellationToken) => catalog.Database.MigrateAsync(cancellationToken);

    public void Restore() => copy!.BackupDatabase(Connection);

    public async Task CloseAsync()
    {
        if (copy is not null)
        {
            await copy.DisposeAsync();
        }

        await catalog.Database.CloseConnectionAsync();
    }
}
