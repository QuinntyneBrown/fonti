// Acceptance Test
// Traces to: L2-031
// Description: the catalog stores the name of the environment variable that holds a source's API
// key, never the key.

using Fonti.Domain.Secrets;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Catalog;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class SecretStorageTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public SecretStorageTests() => connection.Open();

    public void Dispose() => connection.Dispose();

    [Fact]
    public async Task A_source_keeps_the_name_of_its_key_and_the_name_survives_a_reload()
    {
        var options = new DbContextOptionsBuilder<CatalogContext>().UseSqlite(connection).Options;
        await using (var catalog = new CatalogContext(options))
        {
            await new CatalogMigrator(catalog).MigrateAsync(CancellationToken.None);
            var source = new Source("src_0001", "Toronto Open Data", new Uri("https://opendata.example/api"));
            source.UseApiKey(new SecretRef("OPEN_DATA_KEY"));
            catalog.Sources.Add(source);
            await catalog.SaveChangesAsync();
        }

        await using var reopened = new CatalogContext(options);
        Assert.Equal("OPEN_DATA_KEY", (await reopened.Sources.SingleAsync()).ApiKey?.Name);
        Assert.Equal("OPEN_DATA_KEY", Stored("SELECT ApiKeyEnv FROM Sources"));
    }

    [Theory]
    [InlineData("sk-ant-not-a-real-key")]
    [InlineData("3f9a1c2e7b4d8a60")]
    [InlineData("")]
    [InlineData("MY KEY")]
    public void A_value_that_is_not_the_name_of_a_variable_is_refused_and_not_repeated(string value)
    {
        var failure = Assert.Throws<ArgumentException>(() => new SecretRef(value));

        if (value.Length > 0)
        {
            Assert.DoesNotContain(value, failure.Message);
        }
    }

    private object? Stored(string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
