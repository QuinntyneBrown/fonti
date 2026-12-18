// Acceptance Test
// Traces to: L2-006, L2-007, L2-062
// Description: fonti sources import adds the sources of a list in the shape of Oggio's sources.json
// to a topic as proposed html sources, without a request to any of them.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class ImportSourcesTests : IDisposable
{
    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void Each_entry_becomes_a_proposed_html_source_in_the_topic()
    {
        var file = Write(
            Entry("https://www.botg.ca/holidaypantomime", terms: "https://www.botg.ca/robots.txt", venue: "Oakville Centre for the Performing Arts"),
            Entry("https://onkids.ca/mississauga/", terms: "https://onkids.ca/terms/"));

        var result = CliRunner.Run(home, "sources", "import", file, "--topic", "Oggio");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Added 2, already in the catalog 0, skipped 0.", result.Output);
        Assert.Empty(home.Sites.Visits);
        var first = Source("src_0001");
        Assert.Equal("Oakville Centre for the Performing Arts", first.GetProperty("name").GetString());
        Assert.Equal("https://www.botg.ca/holidaypantomime", first.GetProperty("url").GetString());
        Assert.Equal("html", first.GetProperty("type").GetString());
        Assert.Equal("Proposed", first.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("termsUrl").ValueKind);
        Assert.Equal("Imported from sources.json", first.GetProperty("reason").GetString());
        Assert.Equal("oggio", Assert.Single(first.GetProperty("topics").EnumerateArray()).GetString());
        var second = Source("src_0002");
        Assert.Equal("onkids.ca", second.GetProperty("name").GetString());
        Assert.Equal("https://onkids.ca/terms/", second.GetProperty("termsUrl").GetString());
    }

    [Fact]
    public void A_source_already_in_the_catalog_is_linked_to_the_topic_and_entries_without_an_address_are_skipped()
    {
        CliRunner.Run(home, "sources", "import", Write(Entry("https://onkids.ca/mississauga/")), "--topic", "babies");
        var file = Write(Entry("https://ONKIDS.ca/mississauga"), Entry("ftp://files.example/list"), new JsonObject { ["Region"] = "Greater Toronto" });

        var result = CliRunner.Run(home, "sources", "import", file, "--topic", "oggio", "--json");

        Assert.Equal(0, result.ExitCode);
        var counts = JsonDocument.Parse(result.Output).RootElement;
        Assert.Equal((0, 1, 2), (counts.GetProperty("added").GetInt32(), counts.GetProperty("alreadyKnown").GetInt32(), counts.GetProperty("skipped").GetInt32()));
        var source = Source("src_0001");
        Assert.Equal("babies oggio", string.Join(' ', source.GetProperty("topics").EnumerateArray().Select(t => t.GetString()).Order()));
        Assert.Equal("Proposed", source.GetProperty("state").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    [InlineData("""{ "SchoolYears": [] }""")]
    [InlineData("""[ { "Url": "https://onkids.ca/" } ]""")]
    public void A_file_that_is_not_a_source_list_saves_nothing(string? text)
    {
        var file = Path.Combine(home.Path, "sources.json");
        if (text is not null)
        {
            Directory.CreateDirectory(home.Path);
            File.WriteAllText(file, text);
        }

        var result = CliRunner.Run(home, "sources", "import", file, "--topic", "oggio");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Give a JSON file with a Sources list, such as Oggio's sources.json.", result.Error);
        Assert.Equal("No sources yet.", CliRunner.Run(home, "sources").Output.Trim());
    }

    [Fact]
    public void A_topic_without_a_letter_or_digit_is_refused()
    {
        var result = CliRunner.Run(home, "sources", "import", Write(Entry("https://onkids.ca/")), "--topic", "  ");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Give a topic of 1 to 200 characters.", result.Error);
    }

    private static JsonObject Entry(string url, string? terms = null, string? venue = null)
    {
        var entry = new JsonObject { ["Region"] = "Greater Toronto", ["Url"] = url, ["Approved"] = true };
        if (terms is not null)
        {
            entry["Terms"] = terms;
        }

        if (venue is not null)
        {
            entry["Venues"] = new JsonObject { [venue] = new JsonObject { ["Latitude"] = 43.4444 } };
        }

        return entry;
    }

    private string Write(params JsonObject[] entries)
    {
        Directory.CreateDirectory(home.Path);
        var file = Path.Combine(home.Path, "sources.json");
        File.WriteAllText(file, new JsonObject { ["SchoolYears"] = new JsonArray(), ["Sources"] = new JsonArray(entries) }.ToJsonString());
        return file;
    }

    private JsonElement Source(string id) => JsonDocument.Parse(CliRunner.Run(home, "source", id, "--json").Output).RootElement;
}
