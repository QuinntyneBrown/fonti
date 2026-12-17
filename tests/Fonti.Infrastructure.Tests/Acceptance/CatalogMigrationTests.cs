// Acceptance Test
// Traces to: L2-005
// Description: a catalog with an older schema is migrated in order before anything else, and a
// failed migration leaves it exactly as it was. The catalog is fonti.db in the data folder.

using Fonti.Infrastructure.Catalog;
using Fonti.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class CatalogMigrationTests
{
    private readonly FakeCatalogDatabase database = new("1_Create", "2_Rename", "3_Index");

    [Fact]
    public async Task An_older_schema_is_migrated_in_order()
    {
        database.Applied.Add("1_Create");

        await Migrate();

        Assert.Equal(["1_Create", "2_Rename", "3_Index"], database.Applied);
        Assert.False(database.IsOpen);
    }

    [Fact]
    public async Task A_failed_migration_leaves_the_catalog_unchanged()
    {
        database.Applied.Add("1_Create");
        database.Fails = ("3_Index", new FakeDatabaseException("no such table"));

        var failure = await Assert.ThrowsAsync<CatalogException>(Migrate);

        Assert.Contains("unchanged", failure.Message);
        Assert.Contains("no such table", failure.Message);
        Assert.Equal(["1_Create"], database.Applied);
        Assert.False(database.IsOpen);
    }

    [Fact]
    public async Task Stopping_during_a_migration_leaves_the_catalog_unchanged()
    {
        database.Applied.Add("1_Create");
        database.Fails = ("3_Index", new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(Migrate);

        Assert.Equal(["1_Create"], database.Applied);
    }

    [Fact]
    public async Task A_catalog_from_a_newer_fonti_is_refused()
    {
        database.Applied.AddRange(["1_Create", "2_Rename", "3_Index", "4_Future"]);

        var failure = await Assert.ThrowsAsync<CatalogException>(Migrate);

        Assert.Contains("newer version of Fonti", failure.Message);
        Assert.Contains("4_Future", database.Applied);
    }

    [Fact]
    public void The_catalog_is_fonti_db_in_the_folder_FONTI_HOME_names()
    {
        var home = Path.Combine(Path.GetTempPath(), "fonti-home");
        using var services = Services(home);

        Assert.Equal(Path.Combine(home, "fonti.db"), services.GetRequiredService<ICatalogDatabase>().Location);
    }

    // Nothing is opened here: EF Core compares the model and writes the SQL without a connection.
    [Fact]
    public void The_shipped_migrations_create_the_schema_the_catalog_uses()
    {
        using var services = Services("unused");
        var catalog = services.GetRequiredService<CatalogContext>();

        Assert.False(catalog.Database.HasPendingModelChanges(), "Add a migration for the model's changes.");
        var sql = catalog.GetService<IMigrator>().GenerateScript();
        Assert.All(catalog.Model.GetEntityTypes(), table => Assert.Contains($"CREATE TABLE \"{table.GetTableName()}\"", sql));
    }

    private Task Migrate() => new CatalogMigrator(database).MigrateAsync(CancellationToken.None);

    private static ServiceProvider Services(string home) =>
        new ServiceCollection().AddFontiInfrastructure(name => name == "FONTI_HOME" ? home : null).BuildServiceProvider();
}
