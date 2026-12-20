// Acceptance Test
// Traces to: L2-015, L2-033, L2-034, L2-029, L2-031, L2-036
// Description: fonti run reads an approved, tested source and writes its events to a file in the
// output folder, which appears under its final name only when the job succeeds.

using System.Text.Json;
using Fonti.Application.Fetching;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class RunJobTests : IDisposable
{
    private const string Feed = "https://library.example/events.rss";

    private readonly TemporaryHome home = new();

    public RunJobTests() => home.Variables["LIBRARY_API_KEY"] = "sk-secret-123";

    private string Output => Path.Combine(home.Path, "output");

    private string FinalFile => Path.Combine(Output, "gta-early-years", "src_0001", "20261218T150000Z.json");

    public void Dispose() => home.Dispose();

    [Fact]
    public void A_run_writes_its_events_and_says_where()
    {
        Ready(Items(2));

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains($"Wrote 2 events to {FinalFile}", result.Output);
        Assert.Equal(2, Events(FinalFile).GetArrayLength());
        Assert.Equal("Event 1", Events(FinalFile)[0].GetProperty("title").GetString());
        var run = Runs().Last();
        Assert.Equal((RunKind.Job, RunResult.Succeeded, 2, FinalFile, false), (run.Kind, run.Result, run.Count, run.OutputPath, run.Truncated));
    }

    [Fact]
    public void The_result_can_be_read_as_JSON()
    {
        Ready(Items(2));

        var json = JsonDocument.Parse(CliRunner.Run(home, "run", "src_0001", "--json").Output).RootElement;

        Assert.Equal("succeeded", json.GetProperty("result").GetString());
        Assert.Equal(2, json.GetProperty("events").GetInt32());
        Assert.Equal(FinalFile, json.GetProperty("path").GetString());
        Assert.False(json.GetProperty("truncated").GetBoolean());
    }

    [Fact]
    public void A_limit_stops_the_job_and_marks_it_truncated()
    {
        Ready(Items(3));

        var result = CliRunner.Run(home, "run", "src_0001", "--limit", "2");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Stopped at the limit of 2 events.", result.Output);
        Assert.Equal(2, Events(FinalFile).GetArrayLength());
        Assert.True(Runs().Last().Truncated);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void A_limit_must_be_at_least_one(string limit)
    {
        Ready(Items(1));

        var result = CliRunner.Run(home, "run", "src_0001", "--limit", limit);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("The limit must be at least 1.", result.Error);
    }

    [Fact]
    public void A_dry_run_shows_the_first_three_items_and_writes_nothing()
    {
        Ready(Items(4));

        var result = CliRunner.Run(home, "run", "src_0001", "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Found 4 events. Nothing was written, because this was a dry run.", result.Output);
        Assert.Contains("Event 3", result.Output);
        Assert.DoesNotContain("Event 4", result.Output);
        Assert.Empty(Directory.GetFiles(Output, "*", SearchOption.AllDirectories));
        Assert.Null(Runs().Last().OutputPath);
    }

    [Fact]
    public void A_job_that_fails_leaves_no_file()
    {
        Ready(Items(2));
        home.Sites.Has(Feed, Rss(ItemXml(1) + "<item><guid>2</guid><title>Broken").Replace("</channel></rss>", string.Empty), "application/rss+xml");

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("not well-formed", result.Error);
        Assert.Empty(Directory.GetFiles(Output, "*", SearchOption.AllDirectories));
        Assert.Equal(RunResult.Failed, Runs().Last().Result);
    }

    [Fact]
    public void A_job_whose_every_try_fails_is_recorded_as_failed_with_the_last_status()
    {
        Ready(Items(2));
        home.Sites.Fails(Feed, new FetchException(FetchFailure.Refused, "library.example answered 503.", 503));

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("library.example answered 503.", result.Error);
        var run = Runs().Last();
        Assert.Equal((RunKind.Job, RunResult.Failed, "library.example answered 503."), (run.Kind, run.Result, run.Error));
        Assert.Empty(Directory.GetFiles(Output, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void A_job_stopped_with_Ctrl_C_leaves_no_file()
    {
        Ready(Items(2));
        using var stop = new CancellationTokenSource();
        home.Sites.OnFetch = _ => stop.Cancel();

        var result = CliRunner.Run(home, stop.Token, "run", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("fonti: Stopped.", result.Error);
        Assert.Empty(Directory.GetFiles(Output, "*", SearchOption.AllDirectories));
        Assert.Equal(RunResult.Cancelled, Runs().Last().Result);
    }

    [Fact]
    public void Temporary_files_left_by_a_crash_are_deleted_when_fonti_next_runs()
    {
        CliRunner.Run(home, "sources");
        var folder = Directory.CreateDirectory(Path.Combine(Output, "gta-early-years", "src_0009")).FullName;
        var old = Leave(Path.Combine(folder, "20261218T120000Z.json.4f2a.tmp"), TimeSpan.FromHours(2));
        var recent = Leave(Path.Combine(folder, "20261218T145000Z.json.9c1b.tmp"), TimeSpan.FromMinutes(10));
        var finished = Leave(Path.Combine(folder, "20261218T120000Z.json"), TimeSpan.FromHours(2));

        CliRunner.Run(home, "sources");

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(finished));
    }

    [Fact]
    public void A_source_in_no_topic_writes_to_its_own_folder()
    {
        Ready(Items(1), topic: false);

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Contains(Path.Combine(Output, "no-topic", "src_0001", "20261218T150000Z.json"), result.Output);
    }

    [Fact]
    public void A_secret_in_the_events_is_masked_in_the_file()
    {
        Ready(Rss("<item><guid>1</guid><title>Key sk-secret-123 leaked</title><ev:startdate>2026-12-20T10:00:00Z</ev:startdate></item>"));

        CliRunner.Run(home, "run", "src_0001");

        Assert.Contains("Key *** leaked", File.ReadAllText(FinalFile));
        Assert.DoesNotContain("sk-secret-123", File.ReadAllText(FinalFile));
    }

    [Fact]
    public void A_job_that_finds_nothing_writes_no_file()
    {
        Ready(Items(1));
        home.Sites.Has(Feed, Rss(string.Empty), "application/rss+xml");

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Found no events, so no file was written.", result.Output);
        Assert.Empty(Directory.GetFiles(Output, "*", SearchOption.AllDirectories));
        Assert.Equal(RunResult.NothingNew, Runs().Last().Result);
    }

    private string Leave(string path, TimeSpan age)
    {
        File.WriteAllText(path, "{}");
        File.SetLastWriteTimeUtc(path, home.Clock.GetUtcNow().UtcDateTime - age);
        return path;
    }

    /// <summary>An approved feed whose adapter passed its test.</summary>
    private void Ready(string body, bool topic = true)
    {
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Source("Library", new Uri(Feed), SourceType.Rss);
            source.UseApiKey(new Fonti.Domain.Secrets.SecretRef("LIBRARY_API_KEY"));
            if (topic)
            {
                source.AddTo(new Topic("gta-early-years", "GTA early years"));
            }

            catalog.Add(source);
            catalog.SaveChanges();
        }

        home.Sites.Has(Feed, body, "application/rss+xml");
        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "record", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
    }

    private List<Run> Runs()
    {
        using var catalog = home.Catalog.CreateDbContext();
        return [.. catalog.Runs.OrderBy(r => r.Number)];
    }

    private static JsonElement Events(string path) => JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("events");

    private static string Items(int count) => Rss(string.Concat(Enumerable.Range(1, count).Select(ItemXml)));

    private static string ItemXml(int number) => $"<item><guid>{number}</guid><title>Event {number}</title><ev:startdate>2026-12-2{number}T10:00:00Z</ev:startdate></item>";

    private static string Rss(string items) =>
        $"<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>{items}</channel></rss>";
}
