// Acceptance Test
// Traces to: L2-017, L2-019
// Description: a job asks only for what changed since its last successful run, writes no file when
// nothing is new, keeps its cursor when it fails, and reads everything again with --full.

using System.Text.Json;
using Fonti.Application.Fetching;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class IncrementalRunTests : IDisposable
{
    private const string Feed = "https://library.example/events.rss";
    private const string Page = "https://library.example/events";
    private const string Rfc1123 = "Wed, 16 Dec 2026 09:00:00 GMT";

    /// <summary>An adapter that keeps its cursor: the key of the last item it read, which it asks for the items after.</summary>
    private const string Paging = """
        using System.Runtime.CompilerServices;
        using AngleSharp.Html.Parser;
        using Fonti.Adapters;
        using Fonti.Application.Adapters;
        using Fonti.Application.Fetching;
        using Fonti.Domain.Sources;

        public sealed class LibraryEvents : IAdapter
        {
            public AdapterInfo Describe() => new("generated", "1.0.0", [SourceType.Html], []);

            public async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
            {
                var address = context.Cursor is null ? context.Url : new Uri(context.Url, "?after=" + context.Cursor);
                await using var page = await context.Http.FetchAsync(new FetchRequest(address), cancellationToken);
                var document = await new HtmlParser().ParseDocumentAsync(page.Body, cancellationToken);
                foreach (var element in document.QuerySelectorAll("li.event"))
                {
                    context.NextCursor = element.Id;
                    yield return new SourceItem(element.Id!) { Title = element.TextContent.Trim(), Start = element.GetAttribute("data-start") };
                }
            }
        }
        """;

    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void A_source_that_has_not_changed_since_its_ETag_ends_the_job_with_no_file()
    {
        home.Sites.HasVersion(Feed, Rss(1, 2), "application/rss+xml", etag: "\"v1\"");
        ReadyFeed();
        Assert.Equal(0, CliRunner.Run(home, "run", "src_0001").ExitCode);
        home.Clock.Advance(TimeSpan.FromHours(1));

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Nothing is new since the last run, so no file was written.", result.Output);
        Assert.Equal("\"v1\"", home.Sites.Requests.Last().Headers["If-None-Match"]);
        var run = Runs().Last();
        Assert.Equal((RunResult.NothingNew, 0, null), (run.Result, run.Count, run.OutputPath));
        Assert.Single(Files());
    }

    [Fact]
    public void A_source_that_has_not_changed_since_its_Last_Modified_date_is_asked_with_that_date()
    {
        home.Sites.HasVersion(Feed, Rss(1), "application/rss+xml", lastModified: Rfc1123);
        ReadyFeed();
        CliRunner.Run(home, "run", "src_0001");

        CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(Rfc1123, home.Sites.Requests.Last().Headers["If-Modified-Since"]);
        Assert.Equal(0, Runs().Last().Count);
    }

    [Fact]
    public void Events_that_have_not_changed_are_not_written_again()
    {
        home.Sites.Has(Feed, Rss(1, 2), "application/rss+xml");
        ReadyFeed();
        CliRunner.Run(home, "run", "src_0001");
        home.Clock.Advance(TimeSpan.FromHours(1));

        var unchanged = CliRunner.Run(home, "run", "src_0001");
        home.Sites.Has(Feed, Rss(1, 2, 3).Replace("Event 2", "Event 2, moved"), "application/rss+xml");
        home.Clock.Advance(TimeSpan.FromHours(1));
        var changed = CliRunner.Run(home, "run", "src_0001");

        Assert.Contains("Nothing is new since the last run, so no file was written.", unchanged.Output);
        Assert.Contains("Left out 1: 1 Unchanged.", changed.Output);
        Assert.Equal(["Event 2, moved", "Event 3"], Titles(Runs().Last().OutputPath!));
        Assert.Equal(2, Files().Count);
    }

    [Fact]
    public void A_cursor_is_saved_when_the_job_succeeds_and_given_to_the_next_run()
    {
        ReadyPaging();

        Assert.Equal(0, CliRunner.Run(home, "run", "src_0001").ExitCode);
        Assert.Equal("e2", RememberedCursor());
        home.Clock.Advance(TimeSpan.FromHours(1));
        var second = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(Page + "?after=e2", home.Sites.Visits.Last());
        Assert.Contains("Wrote 1 event", second.Output);
        Assert.Equal("e3", RememberedCursor());
    }

    [Fact]
    public void A_job_that_fails_leaves_the_cursor_and_the_saved_versions_as_they_were()
    {
        ReadyPaging();
        CliRunner.Run(home, "run", "src_0001");
        home.Sites.Fails(Page + "?after=e2", new FetchException(FetchFailure.ConnectionFailed, "library.example could not be reached."));

        var failed = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(1, failed.ExitCode);
        Assert.Equal(RunResult.Failed, Runs().Last().Result);
        Assert.Equal("e2", RememberedCursor());
    }

    [Fact]
    public void Full_ignores_the_cursor_and_the_saved_versions_and_writes_every_event()
    {
        home.Sites.HasVersion(Feed, Rss(1, 2), "application/rss+xml", etag: "\"v1\"");
        ReadyFeed();
        CliRunner.Run(home, "run", "src_0001");
        home.Clock.Advance(TimeSpan.FromHours(1));

        var result = CliRunner.Run(home, "run", "src_0001", "--full");

        Assert.Contains("Wrote 2 events", result.Output);
        Assert.False(home.Sites.Requests.Last().Headers.ContainsKey("If-None-Match"));
        Assert.Equal(2, Runs().Last().Count);
    }

    [Fact]
    public void Full_reads_a_paging_source_from_its_start()
    {
        ReadyPaging();
        CliRunner.Run(home, "run", "src_0001");
        home.Clock.Advance(TimeSpan.FromHours(1));

        CliRunner.Run(home, "run", "src_0001", "--full");

        Assert.Equal(Page, home.Sites.Visits.Last());
        Assert.Equal(2, Runs().Last().Count);
    }

    [Fact]
    public void A_dry_run_saves_nothing_for_the_next_run()
    {
        home.Sites.HasVersion(Feed, Rss(1, 2), "application/rss+xml", etag: "\"v1\"");
        ReadyFeed();

        CliRunner.Run(home, "run", "src_0001", "--dry-run");
        var real = CliRunner.Run(home, "run", "src_0001");

        Assert.False(home.Sites.Requests.Last().Headers.ContainsKey("If-None-Match"));
        Assert.Contains("Wrote 2 events", real.Output);
    }

    private static string Rss(params int[] numbers) =>
        "<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>"
        + string.Concat(numbers.Select(n => $"<item><guid>{n}</guid><title>Event {n}</title><ev:startdate>2026-12-2{n}T10:00:00Z</ev:startdate></item>"))
        + "</channel></rss>";

    private static string Html(params int[] numbers) =>
        "<ul>" + string.Concat(numbers.Select(n => $"<li class=\"event\" id=\"e{n}\" data-start=\"2026-12-2{n}T10:00:00Z\">Event {n}</li>")) + "</ul>";

    private void ReadyFeed() => Ready(Feed, SourceType.Rss, test: true);

    private void ReadyPaging()
    {
        home.Sites.Has(Page, Html(1, 2)).Has(Page + "?after=e2", Html(3));
        Ready(Page, SourceType.Html, test: false);
        home.Model.Writes(
            Paging,
            new { key = "e1", title = "Event 1", start = "2026-12-21T10:00:00Z" },
            new { key = "e2", title = "Event 2", start = "2026-12-22T10:00:00Z" });
        Assert.Equal(0, CliRunner.Run(home, "adapter", "generate", "src_0001").ExitCode);
    }

    private void Ready(string url, SourceType type, bool test)
    {
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Source("Library", new Uri(url), type);
            source.AddTo(new Topic("gta-early-years", "GTA early years"));
            catalog.Add(source);
            catalog.SaveChanges();
        }

        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
        if (test)
        {
            Assert.Equal(0, CliRunner.Run(home, "adapter", "record", "src_0001").ExitCode);
            Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
        }
    }

    private List<string> Files() =>
        [.. Directory.EnumerateFiles(Path.Combine(home.Path, "output"), "*.json", SearchOption.AllDirectories)];

    private static List<string?> Titles(string path) =>
        [.. JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("title").GetString())];

    private string? RememberedCursor()
    {
        using var catalog = home.Catalog.CreateDbContext();
        return catalog.SourceMemories.Single().Cursor;
    }

    private List<Run> Runs()
    {
        using var catalog = home.Catalog.CreateDbContext();
        return [.. catalog.Runs.OrderBy(r => r.Number)];
    }
}
