// Acceptance Test
// Traces to: L2-012
// Description: JSON API, CSV and sitemap sources get their built-in adapter. The owner adds a
// mapping with fonti source --map, and a source whose mapping lacks a field it needs does not run.

using System.Text.Json;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class MappingCommandTests : IDisposable
{
    private const string Api = "https://data.example/api/events";

    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Theory]
    [InlineData(SourceType.JsonApi, "json-api")]
    [InlineData(SourceType.Csv, "csv")]
    [InlineData(SourceType.Sitemap, "sitemap")]
    public void Each_type_gets_its_built_in_adapter(SourceType type, string adapter)
    {
        Approve(type);

        Assert.Equal(adapter, Source().GetProperty("adapter").GetString());
    }

    [Fact]
    public void A_missing_mapping_is_named_and_the_source_does_not_run()
    {
        Approve(SourceType.JsonApi);

        foreach (var command in new[] { "record", "test" })
        {
            Refused("This source's mapping needs items and key.", "adapter", command, "src_0001");
        }

        Refused("fonti source src_0001 --map items=", "run", "src_0001");
        Assert.Empty(home.Sites.Visits);
    }

    [Fact]
    public void A_mapping_is_added_shown_and_used()
    {
        Approve(SourceType.JsonApi);
        home.Sites.Has(Api, """{"events":[{"id":1,"name":"Baby time"}]}""", "application/json");

        var mapped = CliRunner.Run(home, "source", "src_0001", "--map", "items=events", "--map", "key=id", "--map", "title=name");

        Assert.Equal(0, mapped.ExitCode);
        Assert.Equal(
            new Dictionary<string, string> { ["items"] = "events", ["key"] = "id", ["title"] = "name" },
            Source().GetProperty("mapping").Deserialize<Dictionary<string, string>>());
        Assert.Contains("items=events", CliRunner.Run(home, "source", "src_0001").Output);
        Assert.Contains("Baby time", CliRunner.Run(home, "adapter", "record", "src_0001").Output);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
    }

    [Fact]
    public void Changing_the_mapping_needs_a_new_test()
    {
        Approve(SourceType.JsonApi);
        home.Sites.Has(Api, """{"events":[{"id":1}]}""", "application/json");
        CliRunner.Run(home, "source", "src_0001", "--map", "items=events", "--map", "key=id");
        CliRunner.Run(home, "adapter", "record", "src_0001");
        CliRunner.Run(home, "adapter", "test", "src_0001");

        CliRunner.Run(home, "source", "src_0001", "--map", "title=name");

        Refused("Record a fixture and test this adapter first.", "run", "src_0001");
    }

    [Fact]
    public void An_empty_value_removes_a_field()
    {
        Approve(SourceType.JsonApi);
        CliRunner.Run(home, "source", "src_0001", "--map", "items=events", "--map", "key=id");

        CliRunner.Run(home, "source", "src_0001", "--map", "key=");

        Refused("This source's mapping needs key.", "adapter", "record", "src_0001");
    }

    [Theory]
    [InlineData("colour=red", "colour is not a field of the json-api adapter's mapping. Its fields are: items, key,")]
    [InlineData("items", "Write each field as name=value")]
    public void A_mapping_that_the_adapter_does_not_know_is_refused(string map, string message)
    {
        Approve(SourceType.JsonApi);

        Refused(message, "source", "src_0001", "--map", map);
    }

    [Fact]
    public void A_source_without_an_adapter_has_no_mapping()
    {
        Approve(SourceType.Html);

        Refused("No adapter fits this source yet.", "source", "src_0001", "--map", "key=id");
    }

    private void Refused(string message, params string[] args)
    {
        var result = CliRunner.Run(home, args);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
    }

    private void Approve(SourceType type)
    {
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            catalog.Add(new Source("Open data", new Uri(Api), type));
            catalog.SaveChanges();
        }

        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
    }

    private JsonElement Source() => JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;
}
