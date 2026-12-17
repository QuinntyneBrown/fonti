using Fonti.Infrastructure.Catalog;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Tests.Fakes;

/// <summary>A migrated catalog in memory.</summary>
internal sealed class MemoryCatalog : IDbContextFactory<CatalogContext>, IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public MemoryCatalog()
    {
        connection.Open();
        using var context = CreateDbContext();
        new CatalogMigrator(context).MigrateAsync(default).GetAwaiter().GetResult();
    }

    public CatalogContext CreateDbContext() => new(new DbContextOptionsBuilder<CatalogContext>().UseSqlite(connection).Options);

    /// <summary>Every value in a table, to check what was really stored.</summary>
    public string Dump(string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT * FROM {table}";
        using var reader = command.ExecuteReader();
        var text = new StringWriter();
        while (reader.Read())
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                text.WriteLine($"{reader.GetName(i)}={reader.GetValue(i)}");
            }
        }

        return text.ToString();
    }

    public void Dispose() => connection.Dispose();
}
