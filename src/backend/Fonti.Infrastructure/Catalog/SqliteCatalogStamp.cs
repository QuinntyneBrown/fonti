using Fonti.Application.Sources;
using Fonti.Infrastructure.DataFolders;
using Microsoft.Data.Sqlite;

namespace Fonti.Infrastructure.Catalog;

/// <summary>
/// SQLite's data_version, read on a connection of its own that never writes, so that it changes
/// whenever any other connection commits: this process's or a fonti command's. Tests do not cover
/// this class, because they run no database, so it holds no decisions.
/// </summary>
public sealed class SqliteCatalogStamp(DataFolder folder) : ICatalogStamp, IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private SqliteConnection? connection;

    public async Task<long> ReadAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (connection is null)
            {
                connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = folder.Catalog, Pooling = false }.ToString());
                await connection.OpenAsync(cancellationToken);
            }

            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA data_version";
            return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (connection is not null)
        {
            await connection.DisposeAsync();
        }

        gate.Dispose();
    }
}
