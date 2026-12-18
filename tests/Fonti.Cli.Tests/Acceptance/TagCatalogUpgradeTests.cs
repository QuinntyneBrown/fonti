// Acceptance Test
// Traces to: L2-077, L2-063, L2-074
// Description: a catalog made before shared tags keeps every source's tags, in order, as tags that
// its sources share, when any fonti command opens it. Opening it again adds nothing, and the
// command line uses the same tags.

using System.Text.Json;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Fonti.Testing;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class TagCatalogUpgradeTests : IDisposable
{
    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void Tags_from_before_become_shared_tags_in_the_same_order()
    {
        SeedFromBefore();

        var first = Shown("src_0001");

        Assert.Equal(["prenatal", "toronto"], Tags(first));
        Assert.Equal(["prenatal"], Tags(Shown("src_0002")));
        Assert.Empty(Tags(Shown("src_0003")));
        using var catalog = home.Catalog.CreateDbContext();
        Assert.Equal(["prenatal", "toronto"], catalog.Tags.OrderBy(t => t.Number).Select(t => t.Name));
        Assert.Equal(
            [("src_0001", "prenatal", 0), ("src_0001", "toronto", 1), ("src_0002", "prenatal", 0)],
            catalog.TagAssignments.Where(a => a.Kind == RecordKind.Source).OrderBy(a => a.RecordId).ThenBy(a => a.Position)
                .Select(a => new { a.RecordId, a.Tag.Name, a.Position }).AsEnumerable().Select(a => (a.RecordId, a.Name, a.Position)));
    }

    [Fact]
    public void A_tag_from_before_has_the_owner_as_its_creator_and_no_date()
    {
        SeedFromBefore();

        CliRunner.Run(home, "sources");

        using var catalog = home.Catalog.CreateDbContext();
        Assert.All(catalog.Tags, tag =>
        {
            Assert.Equal((Tag.Owner, null, TagColour.Slate, null), (tag.CreatedBy, tag.CreatedAt, tag.Colour, tag.Description));
            Assert.Equal(tag.Name, tag.LookupName);
        });
        Assert.Equal(["tag_0001", "tag_0002"], catalog.Tags.AsEnumerable().Select(t => t.Id).Order());
    }

    [Fact]
    public void The_other_marks_of_a_source_are_unchanged()
    {
        SeedFromBefore();

        var first = Shown("src_0001");

        Assert.True(first.GetProperty("favourite").GetBoolean());
        Assert.Equal(4, first.GetProperty("rating").GetInt32());
        Assert.Equal("Ask about the winter schedule", first.GetProperty("note").GetString());
        Assert.Equal("private", first.GetProperty("visibility").GetString());
    }

    [Fact]
    public void Opening_the_catalog_again_adds_nothing()
    {
        SeedFromBefore();
        CliRunner.Run(home, "sources");
        var before = Counts();

        CliRunner.Run(home, "sources");
        var again = Shown("src_0001");

        Assert.Equal((2, 3), before);
        Assert.Equal(before, Counts());
        Assert.Equal(["prenatal", "toronto"], Tags(again));
    }

    [Fact]
    public void A_catalog_with_no_tags_has_none_after_the_upgrade()
    {
        using (var catalog = home.Catalog.CreateDbContext())
        {
            catalog.Add(new Source("Library feed", new Uri("https://library.example/events.rss"), SourceType.Rss));
            catalog.SaveChanges();
        }

        Assert.Equal(0, CliRunner.Run(home, "sources").ExitCode);
        Assert.Equal((0, 0), Counts());
    }

    [Fact]
    public void The_command_line_assigns_the_tag_that_other_sources_hold()
    {
        SeedFromBefore();

        var tagged = CliRunner.Run(home, "source", "src_0003", "--tag", " Prenatal ", "--tag", "york region", "--json");
        CliRunner.Run(home, "source", "src_0003", "--tag", "PRENATAL");

        Assert.Equal(["prenatal", "york region"], Tags(JsonDocument.Parse(tagged.Output).RootElement));
        using var catalog = home.Catalog.CreateDbContext();
        Assert.Equal(["prenatal", "toronto", "york region"], catalog.Tags.OrderBy(t => t.Number).Select(t => t.Name));
        Assert.Equal(3, catalog.TagAssignments.Count(a => a.Tag.Name == "prenatal"));
        Assert.Equal(home.Clock.GetUtcNow(), catalog.Tags.Single(t => t.Name == "york region").CreatedAt);
    }

    [Fact]
    public void Removing_a_tag_from_its_last_source_leaves_the_tag()
    {
        SeedFromBefore();

        var untagged = CliRunner.Run(home, "source", "src_0001", "--untag", "Toronto", "--json");

        Assert.Equal(["prenatal"], Tags(JsonDocument.Parse(untagged.Output).RootElement));
        Assert.Equal((2, 2), Counts());
    }

    [Fact]
    public void A_source_still_holds_at_most_20_tags()
    {
        SeedFromBefore();
        var twenty = Enumerable.Range(1, 18).SelectMany(i => new[] { "--tag", $"tag {i}" }).ToArray();
        Assert.Equal(0, CliRunner.Run(home, ["source", "src_0001", .. twenty]).ExitCode);

        var refused = CliRunner.Run(home, "source", "src_0001", "--tag", "one more");

        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("A source can have at most 20 tags.", refused.Error);
        Assert.Equal(20, Tags(Shown("src_0001")).Count);
        Assert.Equal(0, CliRunner.Run(home, "source", "src_0001", "--tag", "tag 18").ExitCode);
    }

    private void SeedFromBefore()
    {
        using var catalog = home.Catalog.CreateDbContext();
        var peel = catalog.AddTagged(new Source("Peel prenatal classes", new Uri("https://peelhealth.example/prenatal"), SourceType.Rss), "prenatal", "toronto");
        peel.MarkFavourite(true);
        peel.Rate(4);
        peel.WriteNote("Ask about the winter schedule", home.Clock.GetUtcNow());
        peel.SetVisibility(Visibility.Private);
        catalog.AddTagged(new Source("Toronto library", new Uri("https://library.example/events.rss"), SourceType.Rss), "prenatal");
        catalog.Add(new Source("York open houses", new Uri("https://york.example/open-houses"), SourceType.Html));
        catalog.SaveChanges();
    }

    private JsonElement Shown(string id) => JsonDocument.Parse(CliRunner.Run(home, "source", id, "--json").Output).RootElement;

    private static List<string?> Tags(JsonElement source) => [.. source.GetProperty("tags").EnumerateArray().Select(t => t.GetString())];

    private (int Tags, int Assignments) Counts()
    {
        using var catalog = home.Catalog.CreateDbContext();
        return (catalog.Tags.Count(), catalog.TagAssignments.Count());
    }
}
