// Acceptance Test
// Traces to: L2-035, L2-026
// Description: a source that stops returning items, cannot read many of them, fails 3 runs in a row
// or meets a bot check is marked Needs attention, and batches skip it until the owner clears it.

using System.Text.Json;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class SourceHealthTests : IDisposable
{
    private const string Topic = "gta-early-years";
    private const string Feed = "https://library.example/events.rss";
    private const string Csv = "https://data.example/events.csv";

    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void A_full_run_with_no_items_after_3_runs_with_items_needs_attention()
    {
        ReadyFeed();
        RunTimes(3);
        home.Sites.Has(Feed, Rss(), "application/rss+xml");

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("src_0001 needs attention: Returned no items.", result.Output);
        Assert.Equal("Returned no items", Catalogued(1).Attention);
    }

    [Fact]
    public void A_run_with_no_items_after_fewer_good_runs_does_not()
    {
        ReadyFeed();
        RunTimes(2);
        home.Sites.Has(Feed, Rss(), "application/rss+xml");

        CliRunner.Run(home, "run", "src_0001");

        Assert.Null(Catalogued(1).Attention);
    }

    [Fact]
    public void A_run_that_cannot_read_more_than_a_tenth_of_its_items_needs_attention_with_the_share()
    {
        ReadyCsv("id,title,start\n" + string.Concat(Enumerable.Range(1, 8).Select(n => $"{n},Event {n},2026-12-2{n % 9}T10:00:00Z\n")) + ",No key,\n,No key either,\n");

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("20% of items could not be read", Catalogued(1).Attention);
        Assert.Contains("needs attention: 20% of items could not be read.", result.Output);
    }

    [Fact]
    public void A_tenth_or_less_that_cannot_be_read_is_not_a_problem()
    {
        ReadyCsv("id,title,start\n" + string.Concat(Enumerable.Range(1, 9).Select(n => $"{n},Event {n},2026-12-2{n % 9}T10:00:00Z\n")) + ",No key,\n");

        CliRunner.Run(home, "run", "src_0001");

        Assert.Null(Catalogued(1).Attention);
    }

    [Fact]
    public void A_source_that_fails_3_runs_in_a_row_is_skipped_by_batches_until_cleared()
    {
        ReadyFeed();
        home.Sites.Fails(Feed, new FetchException(FetchFailure.ConnectionFailed, "library.example could not be reached."));
        RunTimes(2);
        Assert.Null(Catalogued(1).Attention);

        CliRunner.Run(home, "run", "src_0001");
        Assert.Equal("Failed 3 runs in a row", Catalogued(1).Attention);
        home.Sites.Has(Feed, Rss(1, 2), "application/rss+xml");
        var visits = home.Sites.Visits.Count;
        var skipped = CliRunner.Run(home, "run", "--topic", Topic);
        var cleared = CliRunner.Run(home, "source", "src_0001", "--clear");
        var batch = CliRunner.Run(home, "run", "--topic", Topic);

        Assert.Null(Catalogued(1).Attention);
        Assert.Equal(0, skipped.ExitCode);
        Assert.Contains("Skipped src_0001, which needs attention: Failed 3 runs in a row. Clear it with: fonti source src_0001 --clear", skipped.Output);
        Assert.Contains("src_0001 no longer needs attention.", cleared.Output);
        Assert.Contains("Ran 1 source: 1 succeeded.", batch.Output);
        Assert.Equal(visits + 1, home.Sites.Visits.Count);
    }

    [Fact]
    public void A_source_that_asks_for_a_sign_in_or_a_bot_check_needs_attention_at_once()
    {
        ReadyFeed();
        home.Sites.Fails(Feed, new FetchException(FetchFailure.Challenged, "The source asked for a sign-in or a bot check."));

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Equal("The source asked for a sign-in or a bot check", Catalogued(1).Attention);
    }

    [Fact]
    public void Sources_that_need_attention_are_listed_and_shown()
    {
        ReadyFeed();
        home.Sites.Fails(Feed, new FetchException(FetchFailure.Challenged, "The source asked for a sign-in or a bot check."));
        CliRunner.Run(home, "run", "src_0001");

        var list = CliRunner.Run(home, "sources", "--attention");
        var shown = CliRunner.Run(home, "source", "src_0001");
        var json = JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;

        Assert.Contains("Needs attention", list.Output);
        Assert.Contains("The source asked for a sign-in or a bot check", shown.Output);
        Assert.Contains("fonti source src_0001 --clear", shown.Output);
        Assert.Equal("The source asked for a sign-in or a bot check", json.GetProperty("attention").GetString());
    }

    [Fact]
    public void Clearing_a_source_that_needs_no_attention_says_so()
    {
        ReadyFeed();

        var result = CliRunner.Run(home, "source", "src_0001", "--clear");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("src_0001 does not need attention.", result.Output);
    }

    private void RunTimes(int times)
    {
        for (var run = 0; run < times; run++)
        {
            CliRunner.Run(home, "run", "src_0001");
            home.Clock.Advance(TimeSpan.FromHours(1));
        }
    }

    private static string Rss(params int[] numbers) =>
        "<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>"
        + string.Concat(numbers.Select(n => $"<item><guid>{n}</guid><title>Event {n}</title><ev:startdate>2026-12-2{n}T10:00:00Z</ev:startdate></item>"))
        + "</channel></rss>";

    private void ReadyFeed()
    {
        home.Sites.Has(Feed, Rss(1, 2), "application/rss+xml");
        Ready(Feed, SourceType.Rss);
    }

    private void ReadyCsv(string csv)
    {
        home.Sites.Has(Csv, "id,title,start\n1,Event 1,2026-12-21T10:00:00Z\n", "text/csv");
        Ready(Csv, SourceType.Csv, "key=id");
        home.Sites.Has(Csv, csv, "text/csv");
    }

    private void Ready(string url, SourceType type, string? map = null)
    {
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Source("Events", new Uri(url), type);
            source.AddTo(new Topic(Topic, "GTA early years"));
            catalog.Add(source);
            catalog.SaveChanges();
        }

        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
        if (map is not null)
        {
            Assert.Equal(0, CliRunner.Run(home, "source", "src_0001", "--map", map).ExitCode);
        }

        Assert.Equal(0, CliRunner.Run(home, "adapter", "record", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
    }

    private Source Catalogued(int number)
    {
        using var catalog = home.Catalog.CreateDbContext();
        return catalog.Sources.Single(s => s.Number == number);
    }
}
