// Acceptance Test
// Traces to: L2-006, L2-008
// Description: fonti sources lists and filters the catalog, fonti source shows everything about
// one source, and fonti topics counts each topic's sources by state.

using System.Text.Json;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Catalog;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class SourcesCommandTests : IDisposable
{
    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void Without_sources_the_lists_say_so()
    {
        Assert.Equal("No sources yet.", CliRunner.Run(home, "sources").Output.Trim());
        Assert.Equal("No topics yet.", CliRunner.Run(home, "topics").Output.Trim());
        Assert.Equal("[]", CliRunner.Run(home, "sources", "--json").Output.Trim());
    }

    [Fact]
    public void Sources_are_listed_with_their_last_run()
    {
        Seed();

        var lines = Lines(CliRunner.Run(home, "sources"));

        Assert.Matches(@"^ID\s+NAME\s+TYPE\s+STATE\s+TOPICS\s+LAST RUN$", lines[0]);
        Assert.Matches(@"^src_0001\s+Library feed\s+rss\s+Approved\s+babies, libraries\s+Failed$", lines[1]);
        Assert.Matches(@"^src_0002\s+Open data\s+json-api\s+Proposed\s+libraries\s+Never$", lines[2]);
        Assert.Matches(@"^src_0003\s+Old feed\s+rss\s+Retired\s+libraries\s+Never$", lines[3]);
    }

    [Theory]
    [InlineData("src_0001", "--state", "Approved", "--type", "rss")]
    [InlineData("src_0001", "--state", "approved")]
    [InlineData("src_0001 src_0003", "--type", "rss")]
    [InlineData("src_0001", "--topic", "babies")]
    [InlineData("src_0002", "--topic", "libraries", "--type", "json-api", "--state", "Proposed")]
    [InlineData("", "--topic", "babies", "--state", "Retired")]
    public void Filters_can_be_combined(string expected, params string[] filters)
    {
        Seed();

        var listed = JsonDocument.Parse(CliRunner.Run(home, ["sources", "--json", .. filters]).Output).RootElement;

        Assert.Equal(expected, string.Join(' ', listed.EnumerateArray().Select(s => s.GetProperty("id").GetString())));
    }

    [Fact]
    public void Filters_that_match_nothing_say_so()
    {
        Seed();

        Assert.Equal("No sources match.", CliRunner.Run(home, "sources", "--topic", "knitting").Output.Trim());
    }

    [Theory]
    [InlineData("--type", "pdf", "json-api")]
    [InlineData("--state", "Asleep", "Proposed")]
    public void A_filter_value_that_does_not_exist_is_refused(string option, string value, string valid)
    {
        var result = CliRunner.Run(home, "sources", option, value);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(valid, result.Error);
    }

    [Fact]
    public void One_source_is_shown_in_full()
    {
        Seed();

        var text = CliRunner.Run(home, "source", "src_0001").Output;

        foreach (var part in new[]
        {
            "Library feed", "https://library.example/events.rss", "Every event at the library", "It lists dated baby events",
            "https://library.example/terms", "open", "Allows /events.rss", "60 requests a minute", "https://library.example/events",
            "Baby storytime", "Central branch", "Page was empty",
        })
        {
            Assert.Contains(part, text);
        }

        var json = JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;
        Assert.Equal("Baby storytime", Assert.Single(json.GetProperty("sample").EnumerateArray()).GetProperty("title").GetString());
        var runs = json.GetProperty("runs").EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToList();
        Assert.Equal((10, "run_0012"), (runs.Count, runs[0]));
    }

    [Theory]
    [InlineData("src_0099")]
    [InlineData("src_1")]
    [InlineData("library")]
    public void An_ID_that_does_not_exist_is_refused(string id)
    {
        Seed();

        var result = CliRunner.Run(home, "source", id);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("No source with that ID.", result.Error);
    }

    [Fact]
    public void Topics_count_their_sources_in_each_state()
    {
        Seed();

        var lines = Lines(CliRunner.Run(home, "topics"));

        Assert.Matches(@"^ID\s+NAME\s+PROPOSED\s+APPROVED\s+REJECTED\s+RETIRED$", lines[0]);
        Assert.Matches(@"^babies\s+Babies\s+0\s+1\s+0\s+0$", lines[1]);
        Assert.Matches(@"^libraries\s+Libraries\s+1\s+1\s+0\s+1$", lines[2]);
    }

    [Fact]
    public void Text_from_a_page_cannot_control_the_terminal()
    {
        CliRunner.Run(home, "sources");
        Save(catalog => catalog.Add(new Source("Li\u001b[2Jbrary\nsrc_9999  Fake\u009b", new Uri("https://library.example/"), SourceType.Html)));

        var output = CliRunner.Run(home, "sources").Output;

        Assert.DoesNotContain('\u001b', output);
        Assert.DoesNotContain('\u009b', output);
        Assert.Equal(2, output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    private static string[] Lines(CliResult result) =>
        [.. result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r'))];

    private void Seed()
    {
        CliRunner.Run(home, "sources");
        var libraries = Topic.Named("Libraries");
        var babies = Topic.Named("Babies");
        var start = new DateTimeOffset(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);
        var feed = new Source("Library feed", new Uri("https://library.example/events.rss"), SourceType.Rss)
        {
            Description = "Every event at the library", Reason = "It lists dated baby events", Access = SourceAccess.Open,
            TermsUrl = new Uri("https://library.example/terms"), RobotsVerdict = "Allows /events.rss",
            RateLimit = "60 requests a minute", Origin = new Uri("https://library.example/events"), SampledAt = start,
            Sample = [new SampleItem("Baby storytime", start.AddDays(2), "Central branch", null)],
        };
        feed.AddTo(libraries);
        feed.AddTo(babies);
        var api = new Source("Open data", new Uri("https://data.example/api"), SourceType.JsonApi);
        api.AddTo(libraries);
        var old = new Source("Old feed", new Uri("https://old.example/rss"), SourceType.Rss);
        old.AddTo(libraries);
        foreach (var source in new[] { feed, api, old })
        {
            Save(catalog =>
            {
                foreach (var topic in source.Topics.Where(t => catalog.Topics.Any(saved => saved.Slug == t.Slug)))
                {
                    catalog.Attach(topic);
                }

                catalog.Add(source);
            });
        }

        // States are set directly: approving and retiring arrive in later slices.
        Save(catalog =>
        {
            catalog.Entry(catalog.Sources.Single(s => s.Number == 1)).Property(s => s.State).CurrentValue = SourceState.Approved;
            catalog.Entry(catalog.Sources.Single(s => s.Number == 3)).Property(s => s.State).CurrentValue = SourceState.Retired;
        });
        for (var i = 1; i <= 12; i++)
        {
            var run = new Run(RunKind.Job, "src_0001", "libraries", start.AddHours(i));
            if (i == 12)
            {
                run.Fail("Page was empty", 1, start.AddHours(i).AddSeconds(2));
            }
            else
            {
                run.Succeed(i, "output/a.json", 1, start.AddHours(i).AddSeconds(2));
            }

            Save(catalog => catalog.Add(run));
        }
    }

    private void Save(Action<CatalogContext> change)
    {
        using var catalog = home.Catalog.CreateDbContext();
        change(catalog);
        catalog.SaveChanges();
    }
}
