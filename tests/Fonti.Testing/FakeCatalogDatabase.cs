using System.Data.Common;
using Fonti.Infrastructure.Catalog;

namespace Fonti.Testing;

/// <summary>The catalog's database file, as a list of migrations in memory. It commits each on its own, as SQLite does.</summary>
public sealed class FakeCatalogDatabase(params string[] known) : ICatalogDatabase
{
    private List<string> backup = [];

    public string Location { get; set; } = "fonti.db";

    public IReadOnlyList<string> KnownMigrations { get; } = known;

    public List<string> Applied { get; private set; } = [];

    /// <summary>Set to make opening fail, as a damaged file does.</summary>
    public string? Damage { get; set; }

    /// <summary>Set to the migration that throws, and what it throws.</summary>
    public (string Migration, Exception Failure)? Fails { get; set; }

    public bool IsOpen { get; private set; }

    public Task<IReadOnlyList<string>> OpenAsync(CancellationToken cancellationToken)
    {
        if (Damage is not null)
        {
            throw new FakeDatabaseException(Damage);
        }

        IsOpen = true;
        return Task.FromResult<IReadOnlyList<string>>([.. Applied]);
    }

    public Task BackUpAsync(CancellationToken cancellationToken)
    {
        backup = [.. Applied];
        return Task.CompletedTask;
    }

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        foreach (var migration in KnownMigrations.Except(Applied).ToList())
        {
            if (Fails is { } fails && fails.Migration == migration)
            {
                throw fails.Failure;
            }

            Applied.Add(migration);
        }

        return Task.CompletedTask;
    }

    public void Restore() => Applied = backup;

    public Task CloseAsync()
    {
        IsOpen = false;
        return Task.CompletedTask;
    }
}

public sealed class FakeDatabaseException(string message) : DbException(message);
