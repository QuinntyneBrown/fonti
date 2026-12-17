// Acceptance Test
// Traces to: L2-016, L2-018
// Description: fonti run --topic and --due run sources as a batch that one failure does not stop,
// with a summary and an exit code for all, some or no successes; fonti schedule sets an interval.

using System.Text.Json;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class BatchRunTests : IDisposable
{
    private const string Topic = "gta-early-years";

    private readonly TemporaryHome home = new();

    public void Dispose() => home.Dispose();

    [Fact]
    public void Every_approved_source_in_the_topic_runs_and_the_summary_lists_each()
    {
        Ready("https://library.example/events.rss", "https://parks.example/events.rss");
        Propose("https://other.example/events.rss");

        var result = CliRunner.Run(home, "run", "--topic", Topic);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Ran 2 sources: 2 succeeded.", result.Output);
        Assert.Contains("src_0001", result.Output);
        Assert.Contains("src_0002", result.Output);
        Assert.DoesNotContain("src_0003", result.Output);
        Assert.DoesNotContain("https://other.example/events.rss", home.Sites.Visits);
    }

    [Fact]
    public void A_failure_in_one_source_does_not_stop_the_others_and_the_exit_code_is_3()
    {
        Ready("https://library.example/events.rss", "https://parks.example/events.rss");
        home.Sites.Fails("https://library.example/events.rss", new FetchException(FetchFailure.ConnectionFailed, "library.example could not be reached."));

        var result = CliRunner.Run(home, "run", "--topic", Topic, "--json");

        Assert.Equal(3, result.ExitCode);
        var sources = JsonDocument.Parse(result.Output).RootElement.GetProperty("sources").EnumerateArray().ToList();
        Assert.Equal(
            [("src_0001", "failed", "library.example could not be reached."), ("src_0002", "succeeded", null)],
            sources.Select(s => (s.GetProperty("source").GetString(), s.GetProperty("result").GetString(), s.GetProperty("error").GetString())));
        Assert.Equal(2, sources[1].GetProperty("events").GetInt32());
    }

    [Fact]
    public void A_batch_in_which_every_source_fails_exits_with_1()
    {
        Ready("https://library.example/events.rss");
        home.Sites.Fails("https://library.example/events.rss", new FetchException(FetchFailure.ConnectionFailed, "library.example could not be reached."));

        var result = CliRunner.Run(home, "run", "--topic", Topic);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Ran 1 source: 1 failed.", result.Output);
    }

    [Fact]
    public void A_source_that_may_not_run_fails_in_the_batch_with_the_reason()
    {
        Ready("https://library.example/events.rss");
        Propose("https://parks.example/events.rss", approve: true);

        var result = CliRunner.Run(home, "run", "--topic", Topic);

        Assert.Equal(3, result.ExitCode);
        Assert.Contains("Record a fixture and test this adapter first.", result.Output);
    }

    [Fact]
    public void An_unknown_topic_is_refused()
    {
        Ready("https://library.example/events.rss");

        var result = CliRunner.Run(home, "run", "--topic", "nowhere");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("No topic is named nowhere.", result.Error);
    }

    [Fact]
    public void A_schedule_is_saved_and_one_under_15_minutes_is_refused()
    {
        Ready("https://library.example/events.rss");

        var saved = CliRunner.Run(home, "schedule", "src_0001", "--every", "6h");
        var refused = CliRunner.Run(home, "schedule", "src_0001", "--every", "10m");
        var unreadable = CliRunner.Run(home, "schedule", "src_0001", "--every", "often");

        Assert.Equal(0, saved.ExitCode);
        Assert.Contains("src_0001 runs every 6 hours. It is due now.", saved.Output);
        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("The interval must be at least 15 minutes.", refused.Error);
        Assert.Equal(2, unreadable.ExitCode);
        Assert.Contains("Give the interval in minutes, hours or days, such as 30m, 6h or 1d.", unreadable.Error);
        Assert.Equal(TimeSpan.FromHours(6), Catalogued(1).Every);
    }

    [Fact]
    public void Run_due_runs_only_the_sources_whose_interval_has_passed()
    {
        Ready("https://library.example/events.rss", "https://parks.example/events.rss");
        CliRunner.Run(home, "schedule", "src_0001", "--every", "6h");
        CliRunner.Run(home, "schedule", "src_0002", "--every", "1d");

        var first = CliRunner.Run(home, "run", "--due");
        home.Clock.Advance(TimeSpan.FromHours(6));
        var second = CliRunner.Run(home, "run", "--due");
        home.Clock.Advance(TimeSpan.FromMinutes(1));
        var third = CliRunner.Run(home, "run", "--due");

        Assert.Contains("Ran 2 sources: 2 succeeded.", first.Output);
        Assert.Contains("Ran 1 source: 1 succeeded.", second.Output);
        Assert.Contains("src_0001", second.Output);
        Assert.Equal(0, third.ExitCode);
        Assert.Contains("No source is due.", third.Output);
    }

    [Fact]
    public void A_schedule_can_be_removed()
    {
        Ready("https://library.example/events.rss");
        CliRunner.Run(home, "schedule", "src_0001", "--every", "6h");

        var result = CliRunner.Run(home, "schedule", "src_0001", "--every", "off");

        Assert.Contains("src_0001 no longer runs on a schedule.", result.Output);
        Assert.Null(Catalogued(1).Every);
    }

    private static string Rss(string host) =>
        "<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>"
        + $"<item><guid>{host}-1</guid><title>Event 1</title><ev:startdate>2026-12-21T10:00:00Z</ev:startdate></item>"
        + $"<item><guid>{host}-2</guid><title>Event 2</title><ev:startdate>2026-12-22T10:00:00Z</ev:startdate></item>"
        + "</channel></rss>";

    private void Ready(params string[] feeds)
    {
        foreach (var feed in feeds)
        {
            var number = Propose(feed, approve: true);
            Assert.Equal(0, CliRunner.Run(home, "adapter", "record", $"src_{number:0000}").ExitCode);
            Assert.Equal(0, CliRunner.Run(home, "adapter", "test", $"src_{number:0000}").ExitCode);
        }
    }

    private int Propose(string feed, bool approve = false)
    {
        home.Sites.Has(feed, Rss(new Uri(feed).Host), "application/rss+xml");
        CliRunner.Run(home, "sources");
        int number;
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Source("Events", new Uri(feed), SourceType.Rss);
            source.AddTo(catalog.Topics.Find(Topic) ?? new Topic(Topic, "GTA early years"));
            catalog.Add(source);
            catalog.SaveChanges();
            number = source.Number;
        }

        if (approve)
        {
            Assert.Equal(0, CliRunner.Run(home, "approve", $"src_{number:0000}").ExitCode);
        }

        return number;
    }

    private Source Catalogued(int number)
    {
        using var catalog = home.Catalog.CreateDbContext();
        return catalog.Sources.Single(s => s.Number == number);
    }
}
