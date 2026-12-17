// Acceptance Test
// Traces to: L2-005
// Description: a catalog with an older schema is migrated in order before anything else, and a
// failed migration leaves it exactly as it was.

using Fonti.Infrastructure.Catalog;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class CatalogMigrationTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public CatalogMigrationTests() => connection.Open();

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task An_older_schema_is_migrated_in_order_and_keeps_its_data()
    {
        await using var old = new SoundCatalog(connection);
        await old.Database.MigrateAsync("20260101000001_Create", TestContext);
        Execute("INSERT INTO Things (Name) VALUES ('kept')");

        await new CatalogMigrator(old).MigrateAsync(TestContext);

        Assert.Equal(["20260101000001_Create", "20260101000002_Rename", "20260101000003_Index"], Column("SELECT MigrationId FROM __EFMigrationsHistory ORDER BY rowid"));
        Assert.Equal(["kept"], Column("SELECT Title FROM Things"));
    }

    [Fact]
    public async Task A_failed_migration_leaves_the_catalog_unchanged()
    {
        await using var old = new BrokenCatalog(connection);
        await old.Database.MigrateAsync("20260101000001_Create", TestContext);
        Execute("INSERT INTO Things (Name) VALUES ('kept')");
        var before = Schema();

        var failure = await Assert.ThrowsAsync<CatalogException>(() => new CatalogMigrator(old).MigrateAsync(TestContext));

        Assert.Contains("unchanged", failure.Message);
        Assert.Equal(before, Schema());
        Assert.Equal(["20260101000001_Create"], Column("SELECT MigrationId FROM __EFMigrationsHistory"));
        Assert.Equal(["kept"], Column("SELECT Name FROM Things"));
    }

    [Fact]
    public async Task A_catalog_from_a_newer_fonti_is_refused()
    {
        await using var catalog = new SoundCatalog(connection);
        await catalog.Database.MigrateAsync(TestContext);
        Execute("INSERT INTO __EFMigrationsHistory VALUES ('20990101000000_Future', '99.0.0')");

        var failure = await Assert.ThrowsAsync<CatalogException>(() => new CatalogMigrator(catalog).MigrateAsync(TestContext));

        Assert.Contains("newer version of Fonti", failure.Message);
    }

    [Fact]
    public async Task The_shipped_migrations_match_the_model()
    {
        await using var catalog = new CatalogContext(
            new DbContextOptionsBuilder<CatalogContext>().UseSqlite(connection).Options);

        await new CatalogMigrator(catalog).MigrateAsync(TestContext);

        Assert.False(catalog.Database.HasPendingModelChanges(), "Add a migration for the model's changes.");
    }

    private static CancellationToken TestContext => CancellationToken.None;

    private void Execute(string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private List<string> Column(string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var values = new List<string>();
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    private List<string> Schema() => Column("SELECT name || ': ' || coalesce(sql, '') FROM sqlite_master ORDER BY name");
}

internal sealed class SoundCatalog(SqliteConnection connection) : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite(connection);
}

internal sealed class BrokenCatalog(SqliteConnection connection) : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite(connection);
}

internal abstract class CreateThings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("CREATE TABLE Things (Name TEXT NOT NULL)");
}

internal abstract class RenameColumn : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE Things RENAME COLUMN Name TO Title");
}

[DbContext(typeof(SoundCatalog)), Migration("20260101000001_Create")]
internal sealed class SoundCreate : CreateThings;

[DbContext(typeof(SoundCatalog)), Migration("20260101000002_Rename")]
internal sealed class SoundRename : RenameColumn;

[DbContext(typeof(SoundCatalog)), Migration("20260101000003_Index")]
internal sealed class SoundIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("CREATE INDEX IX_Things_Title ON Things (Title)");
}

[DbContext(typeof(BrokenCatalog)), Migration("20260101000001_Create")]
internal sealed class BrokenCreate : CreateThings;

[DbContext(typeof(BrokenCatalog)), Migration("20260101000002_Rename")]
internal sealed class BrokenRename : RenameColumn;

[DbContext(typeof(BrokenCatalog)), Migration("20260101000003_Fails")]
internal sealed class BrokenFails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("INSERT INTO NoSuchTable VALUES (1)");
}
