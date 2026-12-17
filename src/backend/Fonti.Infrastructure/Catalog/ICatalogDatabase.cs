namespace Fonti.Infrastructure.Catalog;

/// <summary>The database file behind the catalog, as far as migrating it needs. Tests use a fake.</summary>
public interface ICatalogDatabase
{
    string Location { get; }

    /// <summary>The migrations this version of Fonti ships, in order.</summary>
    IReadOnlyList<string> KnownMigrations { get; }

    /// <summary>Opens the database, creating it if there is none, and returns the migrations applied to it.</summary>
    Task<IReadOnlyList<string>> OpenAsync(CancellationToken cancellationToken);

    Task BackUpAsync(CancellationToken cancellationToken);

    /// <summary>Applies the pending migrations in order. Each is committed on its own.</summary>
    Task MigrateAsync(CancellationToken cancellationToken);

    /// <summary>Puts back what <see cref="BackUpAsync"/> copied.</summary>
    void Restore();

    Task CloseAsync();
}
