// Acceptance Test
// Traces to: L2-063, L2-074, L2-078
// Description: fonti source sets the owner's marks on a source: favourite, rating, tags, note and
// visibility, and refuses a mark that breaks a rule without changing any of them.

using System.Text.Json;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Catalog;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class SourceMarksCommandTests : IDisposable
{
    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void Marks_are_set_together_and_shown_with_the_source()
    {
        Seed();

        var set = CliRunner.Run(home, "source", "src_0001", "--favourite", "on", "--rating", "4", "--tag", " Peel ", "--tag", "drop-in",
            "--note", "Ask about the winter schedule", "--visibility", "private");

        Assert.Equal(0, set.ExitCode);
        Assert.Equal("src_0001  Favourite · 4 stars · #Peel, #drop-in · Private · Has a note", set.Output.Trim());
        var json = JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;
        Assert.True(json.GetProperty("favourite").GetBoolean());
        Assert.Equal(4, json.GetProperty("rating").GetInt32());
        Assert.Equal(["Peel", "drop-in"], json.GetProperty("tags").EnumerateArray().Select(t => t.GetString()));
        Assert.Equal("Ask about the winter schedule", json.GetProperty("note").GetString());
        Assert.Equal("private", json.GetProperty("visibility").GetString());
        Assert.Contains("Your note        Ask about the winter schedule", CliRunner.Run(home, "source", "src_0001").Output);
    }

    [Fact]
    public void Marks_can_be_cleared()
    {
        Seed();
        CliRunner.Run(home, "source", "src_0001", "--favourite", "on", "--rating", "2", "--tag", "peel", "--note", "Later");

        var cleared = CliRunner.Run(home, "source", "src_0001", "--favourite", "off", "--rating", "none", "--untag", "peel", "--note", "", "--json");

        var json = JsonDocument.Parse(cleared.Output).RootElement;
        Assert.False(json.GetProperty("favourite").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("rating").ValueKind);
        Assert.Empty(json.GetProperty("tags").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("note").ValueKind);
        Assert.Equal("unknown", json.GetProperty("visibility").GetString());
    }

    [Fact]
    public void A_mark_that_breaks_a_rule_is_refused_and_nothing_changes()
    {
        Seed();

        var refused = CliRunner.Run(home, "source", "src_0001", "--favourite", "on", "--tag", "no/slashes");

        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("Use 1 to 60 letters, digits, spaces or hyphens.", refused.Error);
        var json = JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;
        Assert.False(json.GetProperty("favourite").GetBoolean());
    }

    [Theory]
    [InlineData("--rating", "6")]
    [InlineData("--visibility", "secret")]
    [InlineData("--favourite", "yes")]
    public void A_value_that_does_not_exist_is_refused(string option, string value)
    {
        Seed();

        Assert.Equal(2, CliRunner.Run(home, "source", "src_0001", option, value).ExitCode);
    }

    private void Seed()
    {
        CliRunner.Run(home, "sources");
        using var catalog = home.Catalog.CreateDbContext();
        catalog.Add(new Source("Library feed", new Uri("https://library.example/events.rss"), SourceType.Rss));
        catalog.SaveChanges();
    }
}
