// Acceptance Test
// Traces to: L2-021, L2-022
// Description: fonti import writes a file's or a folder's events to an import target, matching them by
// externalId in one transaction per file, after checking every file against Oggio's format.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class ImportTests : IDisposable
{
    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    private string Output => Path.Combine(home.Path, "output", "gta-early-years");

    [Fact]
    public void An_import_counts_what_it_inserted_updated_and_left_unchanged()
    {
        AddLocal();
        var first = Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"), Event("b", "Toddler songs"));
        var second = Write("src_0001/20261218T150000Z.json", Event("a", "Baby time"), Event("b", "Toddler songs, moved"), Event("c", "Stroller walk"));

        var inserted = CliRunner.Run(home, "import", first, "--target", "local");
        var updated = CliRunner.Run(home, "import", second, "--target", "local");

        Assert.Equal(0, inserted.ExitCode);
        Assert.Contains("2 inserted, 0 updated, 0 unchanged.", inserted.Output);
        Assert.Contains("1 inserted, 1 updated, 1 unchanged.", updated.Output);
        Assert.Equal("Toddler songs, moved", home.Imports.Table("local")["fonti:src_0001:b"].Title);
        Assert.Equal(3, home.Imports.Table("local").Count);
    }

    [Fact]
    public void Importing_the_same_file_twice_changes_nothing_the_second_time()
    {
        AddLocal();
        var file = Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"), Event("b", "Toddler songs"));
        CliRunner.Run(home, "import", file, "--target", "local");

        var again = CliRunner.Run(home, "import", file, "--target", "local", "--json");

        var counts = JsonDocument.Parse(again.Output).RootElement;
        Assert.Equal((0, 0, 2), (counts.GetProperty("inserted").GetInt32(), counts.GetProperty("updated").GetInt32(), counts.GetProperty("unchanged").GetInt32()));
        Assert.Equal(2, home.Imports.Table("local").Count);
    }

    [Fact]
    public void An_invalid_file_writes_nothing_and_names_its_first_10_problems()
    {
        AddLocal();
        var events = Enumerable.Range(1, 12).Select(n => Event($"e{n}", $"Event {n}", url: "http://library.example/insecure")).ToArray();
        var file = Write("src_0001/20261218T140000Z.json", events);

        var result = CliRunner.Run(home, "import", file, "--target", "local");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("$.events[0].url", result.Error);
        Assert.Contains("$.events[9].url", result.Error);
        Assert.DoesNotContain("$.events[10].url", result.Error);
        Assert.Contains("and 2 more", result.Error);
        Assert.Empty(home.Imports.Table("local"));
    }

    [Fact]
    public void A_file_that_is_not_JSON_writes_nothing()
    {
        AddLocal();
        var file = Path.Combine(Output, "broken.json");
        Directory.CreateDirectory(Output);
        File.WriteAllText(file, "{ \"events\": [");

        var result = CliRunner.Run(home, "import", file, "--target", "local");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("is not valid JSON", result.Error);
    }

    [Fact]
    public void A_failure_part_way_leaves_nothing_from_that_file()
    {
        AddLocal();
        var file = Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"), Event("b", "Toddler songs"), Event("c", "Stroller walk"));
        home.Imports.FailAfter = 2;

        var result = CliRunner.Run(home, "import", file, "--target", "local");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Nothing from this file was imported", result.Error);
        Assert.Empty(home.Imports.Table("local"));
    }

    [Fact]
    public void A_folder_imports_its_files_in_time_order()
    {
        AddLocal();
        Write("src_0002/20261218T150000Z.json", Event("a", "Later title"));
        Write("src_0001/20261218T140000Z.json", Event("a", "Earlier title"));
        Write("src_0001/notes.txt", Event("x", "Not a Fonti file"));

        var result = CliRunner.Run(home, "import", Output, "--target", "local");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("Later title", home.Imports.Table("local")["fonti:src_0001:a"].Title);
        Assert.True(result.Output.IndexOf("20261218T140000Z", StringComparison.Ordinal) < result.Output.IndexOf("20261218T150000Z", StringComparison.Ordinal));
        Assert.Contains("2 files: 1 inserted, 1 updated, 0 unchanged.", result.Output);
    }

    [Fact]
    public void A_folder_with_one_invalid_file_imports_nothing()
    {
        AddLocal();
        Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"));
        Write("src_0001/20261218T150000Z.json", Event("b", new string('a', 121)));

        var result = CliRunner.Run(home, "import", Output, "--target", "local");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("20261218T150000Z.json", result.Error);
        Assert.Contains("$.events[0].title", result.Error);
        Assert.Empty(home.Imports.Table("local"));
    }

    [Fact]
    public void A_SQLite_target_is_saved_with_its_file()
    {
        var database = Path.Combine(home.Path, "events.db");

        var result = CliRunner.Run(home, "target", "add", "local", "--kind", "sqlite", "--path", database);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Added the import target local", result.Output);
        var target = Assert.Single(Config()["targets"]!.AsArray())!;
        Assert.Equal(("local", "sqlite", database), ((string?)target["name"], (string?)target["kind"], (string?)target["path"]));
    }

    [Fact]
    public void A_server_target_keeps_only_the_name_of_the_variable_that_holds_its_connection_string()
    {
        home.Variables["FONTI_PG"] = "Host=db.example;Password=hunter2";

        CliRunner.Run(home, "target", "add", "warehouse", "--kind", "postgres", "--connection-env", "FONTI_PG");
        var file = Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"));
        var result = CliRunner.Run(home, "import", file, "--target", "warehouse");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("Host=db.example;Password=hunter2", home.Imports.Connections["warehouse"]);
        Assert.DoesNotContain("hunter2", File.ReadAllText(home.Config));
        Assert.Equal("FONTI_PG", (string?)Config()["targets"]![0]!["connectionEnv"]);
    }

    [Fact]
    public void A_server_target_whose_variable_is_not_set_imports_nothing()
    {
        CliRunner.Run(home, "target", "add", "warehouse", "--kind", "sqlserver", "--connection-env", "FONTI_SQL");
        var file = Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"));

        var result = CliRunner.Run(home, "import", file, "--target", "warehouse");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("FONTI_SQL is not set", result.Error);
        Assert.Empty(home.Imports.Table("warehouse"));
    }

    [Theory]
    [InlineData("--kind", "sqlite", "A SQLite target needs --path, the database file.")]
    [InlineData("--kind", "postgres", "A postgres target needs --connection-env")]
    [InlineData("--kind", "oracle", "--kind is sqlite, postgres or sqlserver.")]
    public void A_target_without_what_it_needs_is_refused(string option, string kind, string message)
    {
        var result = CliRunner.Run(home, "target", "add", "local", option, kind);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
    }

    [Fact]
    public void An_unknown_target_is_refused()
    {
        var file = Write("src_0001/20261218T140000Z.json", Event("a", "Baby time"));

        var result = CliRunner.Run(home, "import", file, "--target", "nowhere");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("No import target is named nowhere.", result.Error);
    }

    [Fact]
    public void A_second_target_with_the_same_name_is_refused()
    {
        AddLocal();

        var result = CliRunner.Run(home, "target", "add", "local", "--kind", "sqlite", "--path", Path.Combine(home.Path, "other.db"));

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("An import target named local already exists.", result.Error);
    }

    private void AddLocal() =>
        Assert.Equal(0, CliRunner.Run(home, "target", "add", "local", "--kind", "sqlite", "--path", Path.Combine(home.Path, "events.db")).ExitCode);

    private static JsonObject Event(string key, string title, string url = "https://library.example/events") => new()
    {
        ["externalId"] = $"fonti:src_0001:{key}",
        ["title"] = title,
        ["start"] = "2026-12-19T10:30:00-05:00",
        ["price"] = 0,
        ["url"] = url,
    };

    private string Write(string name, params JsonObject[] events)
    {
        var path = Path.Combine(Output, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, new JsonObject { ["events"] = new JsonArray([.. events]) }.ToJsonString());
        return path;
    }

    private JsonObject Config() => JsonNode.Parse(File.ReadAllText(home.Config))!.AsObject();
}
