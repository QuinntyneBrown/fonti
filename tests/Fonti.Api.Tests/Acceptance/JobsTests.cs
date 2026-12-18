// Acceptance Test
// Traces to: L2-054, L2-016, L2-034, L2-050
// Description: the Jobs screen lists runs by result, source and topic, queues a source or every due one,
// runs them as a batch does, cancels a running job, and opens a run with its record, log, reasons
// left out, first events and file.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class JobsTests : IAsyncLifetime
{
    private const string Feed = "https://library.example/events.rss";

    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task The_list_shows_runs_newest_first_with_a_count_for_each_result_and_searches_by_source()
    {
        var now = host.Clock.GetUtcNow();
        Add(Source("Mississauga Library · events", Feed), Source("Peel Public Health · prenatal classes", "https://peel.example/classes"));
        AddRuns(
            Finished("src_0001", now.AddHours(-3), run => run.Succeed(12, "a.json", 1, now.AddHours(-3).AddSeconds(38), leftOut: new Dictionary<string, int> { ["Undated"] = 4 })),
            Finished("src_0002", now.AddHours(-2), run => run.Fail("Returned no items", 1, now.AddHours(-2).AddSeconds(12))),
            Finished("src_0001", now.AddHours(-1), run => run.Cancel(1, now.AddHours(-1).AddSeconds(41))));

        var all = await GetAsync("/api/jobs");
        var failed = await GetAsync("/api/jobs?result=failed");
        var peel = await GetAsync("/api/jobs?search=peel");

        var counts = all.GetProperty("counts");
        Assert.Equal((3, 0, 0, 1, 1, 1), (counts.GetProperty("all").GetInt32(), counts.GetProperty("running").GetInt32(),
            counts.GetProperty("queued").GetInt32(), counts.GetProperty("succeeded").GetInt32(),
            counts.GetProperty("failed").GetInt32(), counts.GetProperty("cancelled").GetInt32()));
        Assert.Equal(["run_0003", "run_0002", "run_0001"], Ids(all));
        var first = all.GetProperty("rows")[2];
        Assert.Equal("Mississauga Library · events", first.GetProperty("sourceName").GetString());
        Assert.Equal((12, 4), (first.GetProperty("count").GetInt32(), first.GetProperty("leftOut").GetInt32()));
        Assert.Equal(["run_0002"], Ids(failed));
        Assert.Equal("Returned no items", failed.GetProperty("rows")[0].GetProperty("error").GetString());
        Assert.Equal(["run_0002"], Ids(peel));
    }

    [Fact]
    public async Task A_topic_filters_the_runs_and_their_counts_to_its_sources()
    {
        var now = host.Clock.GetUtcNow();
        var early = Topic.Named("Pregnancy and early years");
        var seniors = Topic.Named("Seniors programs");
        var library = Source("Mississauga Library · events", Feed);
        library.AddTo(early);
        var centre = Source("Peel Seniors Centres", "https://seniors.example/feed");
        centre.AddTo(seniors);
        Add(library, centre);
        AddRuns(
            Finished("src_0001", now.AddHours(-3), run => run.Succeed(12, "a.json", 1, now.AddHours(-3).AddSeconds(38))),
            Finished("src_0002", now.AddHours(-2), run => run.Fail("Returned no items", 1, now.AddHours(-2).AddSeconds(12))),
            Finished("src_0001", now.AddHours(-1), run => run.Fail("The feed answered 500.", 1, now.AddHours(-1).AddSeconds(3))));

        var older = await GetAsync($"/api/jobs?topic={seniors.Slug}");
        var failedEarly = await GetAsync($"/api/jobs?topic={early.Slug}&result=failed");

        Assert.Equal(["run_0002"], Ids(older));
        Assert.Equal(1, older.GetProperty("counts").GetProperty("all").GetInt32());
        Assert.Equal(["run_0003"], Ids(failedEarly));
        Assert.Equal((2, 1), (failedEarly.GetProperty("counts").GetProperty("all").GetInt32(), failedEarly.GetProperty("counts").GetProperty("failed").GetInt32()));
        Assert.Equal([early.Slug, seniors.Slug], [.. older.GetProperty("topics").EnumerateArray().Select(t => t.GetProperty("slug").GetString()!)]);
    }

    [Fact]
    public async Task Run_now_queues_a_source_once_then_runs_it_and_writes_its_events()
    {
        await ReadyAsync(Items(2));
        // Hold the first job, so that the second request finds it queued or running.
        using var release = new ManualResetEventSlim();
        host.Sites.OnFetch = _ => release.Wait();

        var (status, _) = await PostAsync("/api/sources/src_0001/run", null);
        var (again, problem) = await PostAsync("/api/sources/src_0001/run", null);
        release.Set();
        await host.Jobs.IdleAsync();
        var jobs = await GetAsync("/api/jobs");

        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.Equal(HttpStatusCode.Conflict, again);
        Assert.Equal("Library is already queued or running.", problem.GetProperty("title").GetString());
        var run = jobs.GetProperty("rows")[0];
        Assert.Equal("succeeded", run.GetProperty("result").GetString());
        Assert.Equal(2, run.GetProperty("count").GetInt32());
        Assert.Equal(0, jobs.GetProperty("queued").GetArrayLength());
    }

    [Fact]
    public async Task A_source_that_cannot_run_is_not_queued()
    {
        Add(Source("Trillium Health · prenatal classes", "https://trillium.example/classes", approve: false));

        var (status, problem) = await PostAsync("/api/sources/src_0001/run", null);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("approve", problem.GetProperty("title").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, (await GetAsync("/api/jobs")).GetProperty("queued").GetArrayLength());
    }

    [Fact]
    public async Task Cancelling_a_running_job_stops_it_and_records_it_as_cancelled()
    {
        await ReadyAsync(Items(2));
        using var fetching = new SemaphoreSlim(0);
        using var release = new SemaphoreSlim(0);
        host.Sites.OnFetch = _ =>
        {
            fetching.Release();
            release.Wait();
        };

        await PostAsync("/api/sources/src_0001/run", null);
        await fetching.WaitAsync();
        var running = (await GetAsync("/api/jobs?result=running")).GetProperty("rows")[0].GetProperty("id").GetString();
        var (status, _) = await PostAsync($"/api/runs/{running}/cancel", null);
        release.Release();
        await host.Jobs.IdleAsync();
        var (again, problem) = await PostAsync($"/api/runs/{running}/cancel", null);

        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.Equal("cancelled", (await GetAsync($"/api/runs/{running}")).GetProperty("line").GetProperty("result").GetString());
        Assert.Equal(HttpStatusCode.Conflict, again);
        Assert.Equal("The run had already finished. Open it to see the result.", problem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_run_shows_its_record_log_reasons_left_out_and_first_20_events_and_downloads_its_file()
    {
        await ReadyAsync(Items(25));
        await PostAsync("/api/sources/src_0001/run", null);
        await host.Jobs.IdleAsync();
        var id = (await GetAsync("/api/jobs")).GetProperty("rows")[0].GetProperty("id").GetString();

        var run = await GetAsync($"/api/runs/{id}");
        using var file = await browser.Http.GetAsync($"/api/runs/{id}/file");

        Assert.Equal("succeeded", run.GetProperty("line").GetProperty("result").GetString());
        Assert.Equal("Library", run.GetProperty("line").GetProperty("sourceName").GetString());
        Assert.True(run.GetProperty("hasFile").GetBoolean());
        Assert.Equal(25, run.GetProperty("eventCount").GetInt32());
        Assert.Equal(20, run.GetProperty("events").GetArrayLength());
        Assert.Equal("Event 1", run.GetProperty("events")[0].GetProperty("title").GetString());
        Assert.Equal(1, run.GetProperty("requests").GetInt32());
        Assert.Contains(run.GetProperty("log").EnumerateArray(), line => line.GetProperty("message").GetString()!.Contains("ended", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("application/json", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", file.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(25, JsonDocument.Parse(await file.Content.ReadAsStringAsync()).RootElement.GetProperty("events").GetArrayLength());
    }

    [Fact]
    public async Task A_failed_run_shows_its_error_and_its_log_only()
    {
        Add(Source("Peel Public Health · prenatal classes", "https://peel.example/classes"));
        // Days before the clock, so that the host's own log file is another.
        var now = host.Clock.GetUtcNow().AddDays(-3);
        AddRuns(Finished("src_0001", now.AddMinutes(-5), run => run.Fail("Returned no items", 1, now.AddMinutes(-5).AddSeconds(12))));
        var logs = Path.Combine(host.Home, "logs");
        Directory.CreateDirectory(logs);
        await File.WriteAllLinesAsync(Path.Combine(logs, $"fonti-{now:yyyyMMdd}.log"),
        [
            $$"""{"@t":"{{now.AddMinutes(-5):O}}","@m":"Job started for src_0001","RunId":"run_0001"}""",
            $$"""{"@t":"{{now.AddMinutes(-5):O}}","@m":"Another run's line","RunId":"run_0099"}""",
            $$"""{"@t":"{{now.AddMinutes(-5).AddSeconds(12):O}}","@m":"The run failed: \"Returned no items\"","@l":"Error","RunId":"run_0001"}""",
        ]);

        var run = await GetAsync("/api/runs/run_0001");
        using var file = await browser.Http.GetAsync("/api/runs/run_0001/file");

        Assert.Equal("Returned no items", run.GetProperty("line").GetProperty("error").GetString());
        Assert.Equal(["Job started for src_0001", "The run failed: Returned no items"], run.GetProperty("log").EnumerateArray().Select(l => l.GetProperty("message").GetString()!).ToArray());
        Assert.Equal("error", run.GetProperty("log")[1].GetProperty("level").GetString());
        Assert.Equal(0, run.GetProperty("events").GetArrayLength());
        Assert.False(run.GetProperty("hasFile").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, file.StatusCode);
    }

    [Fact]
    public async Task Run_all_due_lists_the_due_sources_and_queues_them_skipping_those_that_need_attention()
    {
        var now = host.Clock.GetUtcNow();
        var due = Source("Mississauga Library · events", Feed);
        due.Schedule(TimeSpan.FromDays(1));
        var later = Source("Brampton Library · events", "https://brampton.example/events.rss");
        later.Schedule(TimeSpan.FromDays(1));
        later.Ran(new JobRun(now.AddHours(-1), Succeeded: true));
        var failing = Source("Peel Public Health · prenatal classes", "https://peel.example/classes");
        failing.Schedule(TimeSpan.FromDays(1));
        for (var i = 0; i < 3; i++)
        {
            failing.Ran(new JobRun(now.AddDays(-i - 1), Succeeded: false));
        }

        Add(due, later, failing);

        var preview = await GetAsync("/api/jobs/due");
        var (status, queued) = await PostAsync("/api/jobs/due", null);

        Assert.Equal(["Mississauga Library · events"], preview.GetProperty("due").EnumerateArray().Select(s => s.GetProperty("name").GetString()!).ToArray());
        Assert.Equal("library.example", preview.GetProperty("due")[0].GetProperty("host").GetString());
        Assert.Equal(1, preview.GetProperty("skipped").GetInt32());
        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.Equal(1, queued.GetProperty("queued").GetInt32());
    }

    [Fact]
    public async Task Retry_clears_a_source_that_needs_attention_and_queues_it()
    {
        await ReadyAsync(Items(1));
        using (var catalog = host.Catalog.CreateDbContext())
        {
            var failing = catalog.Sources.Single();
            for (var i = 0; i < 3; i++)
            {
                failing.Ran(new JobRun(host.Clock.GetUtcNow().AddDays(-i - 1), Succeeded: false));
            }

            catalog.SaveChanges();
        }

        var (status, _) = await PostAsync("/api/sources/src_0001/run", new { clear = true });
        await host.Jobs.IdleAsync();

        Assert.Equal(HttpStatusCode.Accepted, status);
        var source = await GetAsync("/api/sources/src_0001");
        Assert.Equal(JsonValueKind.Null, source.GetProperty("line").GetProperty("attention").ValueKind);
        Assert.Equal("succeeded", source.GetProperty("line").GetProperty("lastResult").GetString());
    }

    [Fact]
    public async Task A_missing_run_answers_not_found()
    {
        using var response = await browser.Http.GetAsync("/api/runs/run_9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task ReadyAsync(string rss)
    {
        host.Sites.Has(Feed, rss, "application/rss+xml");
        var source = Source("Library", Feed);
        source.AddTo(new Topic("gta-early-years", "GTA early years"));
        Add(source);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync("/api/sources/src_0001/fixture", null)).Status);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync("/api/sources/src_0001/test", null)).Status);
        host.Sites.Visits.Clear();
    }

    private Source Source(string name, string url, bool approve = true)
    {
        var source = new Source(name, new Uri(url), SourceType.Rss);
        if (approve)
        {
            source.Approve(TermsVerdict.Allows, host.Clock.GetUtcNow().AddDays(-10));
        }

        return source;
    }

    private static Run Finished(string source, DateTimeOffset at, Action<Run> end)
    {
        var run = new Run(RunKind.Job, source, "gta-early-years", at);
        end(run);
        return run;
    }

    private void Add(params Source[] sources)
    {
        using var catalog = host.Catalog.CreateDbContext();
        catalog.AddRange(sources);
        catalog.SaveChanges();
    }

    private void AddRuns(params Run[] runs)
    {
        using var catalog = host.Catalog.CreateDbContext();
        foreach (var run in runs)
        {
            catalog.Add(run);
            catalog.SaveChanges();
        }
    }

    private static List<string?> Ids(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("id").GetString())];

    private static string Items(int count) =>
        "<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>"
        + string.Concat(Enumerable.Range(1, count).Select(n => $"<item><guid>{n}</guid><title>Event {n}</title><ev:startdate>2027-01-{n:00}T10:00:00Z</ev:startdate></item>"))
        + "</channel></rss>";

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(string path, object? body)
    {
        using var request = WebHost.Post(path, body ?? new { });
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);
}
