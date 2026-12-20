// Acceptance Test
// Traces to: L2-090, L2-092, L2-052
// Description: every model question becomes an agent job in the catalog. A question asked again
// while its job is queued or running gets that job. The agent takes the oldest, and reports it
// done or failed. Jobs a stopped fonti serve left running fail when it starts again. The API shows
// the agent, its jobs and one job, never a job's data, and only to a signed-in browser.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class AgentQueueTests : IAsyncLifetime
{
    private WebHost host = null!;
    private Browser browser = null!;

    private AgentQueue Queue => host.Services.GetRequiredService<AgentQueue>();

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        await host.SignInAsync(browser);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    // L2-098. A running server reads the same configuration as the terminal.
    [Fact]
    public async Task Switching_routes_only_new_jobs_and_preserves_local_claim_order()
    {
        var first = await Queue.EnqueueAsync(Ask("First", "{}"), default);
        var file = Path.Combine(host.Home, "config.json");
        await File.WriteAllTextAsync(file, """{"agentQueue":"tutti"}""");
        var remote = await Queue.EnqueueAsync(Ask("Second", "{}"), default);
        await File.WriteAllTextAsync(file, """{"agentQueue":"here"}""");
        Assert.Equal(remote.Id, (await Queue.EnqueueAsync(Ask("Second", "{}"), default)).Id);
        var last = await Queue.EnqueueAsync(Ask("Third", "{}"), default);
        Assert.Equal(first.Id, (await Queue.ClaimNextAsync(default))?.Id);
        Assert.Equal(last.Id, (await Queue.ClaimNextAsync(default))?.Id);
        Assert.Null(await Queue.ClaimNextAsync(default));
    }

    [Fact]
    public async Task A_question_is_kept_as_a_queued_job_and_asking_it_again_gives_the_same_job()
    {
        var first = await Queue.EnqueueAsync(Ask("Judge this page", "{\"page\":\"Story time\"}"), CancellationToken.None);
        var again = await Queue.EnqueueAsync(Ask("Judge this page", "{\"page\":\"Story time\"}"), CancellationToken.None);
        var other = await Queue.EnqueueAsync(Ask("Judge this page", "{\"page\":\"Baby sign\"}"), CancellationToken.None);

        Assert.Equal(first.Id, again.Id);
        Assert.NotEqual(first.Id, other.Id);
        Assert.Equal((AgentJobKind.Ask, AgentJobStatus.Queued, host.Clock.GetUtcNow()), (first.Kind, first.Status, first.QueuedAt));
        Assert.Equal("agent_0001", first.Id);
    }

    [Fact]
    public async Task The_agent_takes_the_oldest_job_and_reports_it_done_or_failed()
    {
        var older = await Queue.EnqueueAsync(Ask("First", "{}"), CancellationToken.None);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        var newer = await Queue.EnqueueAsync(Search("Find prenatal classes in Mississauga"), CancellationToken.None);

        var taken = await Queue.ClaimNextAsync(CancellationToken.None);
        var next = await Queue.ClaimNextAsync(CancellationToken.None);
        var none = await Queue.ClaimNextAsync(CancellationToken.None);
        host.Clock.Advance(TimeSpan.FromSeconds(4));
        await Queue.SucceedAsync(taken!.Id, "{\"verdict\":\"events\"}", CancellationToken.None);
        await Queue.FailAsync(next!.Id, new string('x', 5000), CancellationToken.None);
        var asked = await Queue.EnqueueAsync(Ask("First", "{}"), CancellationToken.None);

        Assert.Equal((older.Id, newer.Id, (AgentJob?)null), (taken.Id, next.Id, none));
        Assert.Equal((AgentJobStatus.Running, 1), (taken.Status, taken.Attempts));
        var done = (await Queue.FindAsync(older.Id, CancellationToken.None))!;
        var failed = (await Queue.FindAsync(newer.Id, CancellationToken.None))!;
        Assert.Equal((AgentJobStatus.Succeeded, "{\"verdict\":\"events\"}", host.Clock.GetUtcNow()), (done.Status, done.Result, done.EndedAt));
        Assert.Equal((AgentJobStatus.Failed, 4000), (failed.Status, failed.Reason!.Length));
        Assert.NotEqual(older.Id, asked.Id);
    }

    [Fact]
    public async Task Jobs_left_running_by_a_stopped_server_fail_when_it_starts_again()
    {
        await using var restarted = await WebHost.StartAsync(before: catalog =>
        {
            using var context = catalog.CreateDbContext();
            var running = new AgentJob(AgentJobKind.Ask, "Judge", "{}", null, "", "hash", DateTimeOffset.UnixEpoch);
            running.Claim(DateTimeOffset.UnixEpoch);
            context.Add(running);
            context.Add(new AgentJob(AgentJobKind.Ask, "Judge", "{}", null, "", "other", DateTimeOffset.UnixEpoch));
            context.SaveChanges();
        });
        var queue = restarted.Services.GetRequiredService<AgentQueue>();

        var stopped = (await queue.FindAsync("agent_0001", CancellationToken.None))!;
        var waiting = (await queue.FindAsync("agent_0002", CancellationToken.None))!;

        Assert.Equal((AgentJobStatus.Failed, "Stopped by a restart"), (stopped.Status, stopped.Reason));
        Assert.Equal(AgentJobStatus.Queued, waiting.Status);
    }

    [Fact]
    public async Task The_status_says_whether_the_agent_is_online_with_its_claude_and_the_jobs_queued_and_running()
    {
        await Queue.EnqueueAsync(Ask("One", "{}"), CancellationToken.None);
        await Queue.EnqueueAsync(Ask("Two", "{}"), CancellationToken.None);
        var running = await Queue.ClaimNextAsync(CancellationToken.None);
        var offline = await GetAsync("/api/agent/status");

        host.Services.GetRequiredService<AgentHeartbeats>().Report(new AgentReport(true, "/Users/owner/.local/bin/claude", "2.1.353 (Claude Code)", running!.Id));
        var online = await GetAsync("/api/agent/status");
        host.Clock.Advance(TimeSpan.FromSeconds(36));
        var silent = await GetAsync("/api/agent/status");

        Assert.False(offline.GetProperty("online").GetBoolean());
        Assert.Equal(JsonValueKind.Null, offline.GetProperty("lastSeen").ValueKind);
        Assert.True(online.GetProperty("online").GetBoolean());
        Assert.True(online.GetProperty("claudeFound").GetBoolean());
        Assert.Equal("/Users/owner/.local/bin/claude", online.GetProperty("claudePath").GetString());
        Assert.Equal("2.1.353 (Claude Code)", online.GetProperty("claudeVersion").GetString());
        Assert.Equal("agent_0001", online.GetProperty("currentJob").GetString());
        Assert.Equal((1, 1), (online.GetProperty("queued").GetInt32(), online.GetProperty("running").GetInt32()));
        Assert.False(silent.GetProperty("online").GetBoolean());
    }

    [Fact]
    public async Task The_jobs_are_listed_newest_first_without_their_data_and_one_job_can_be_read()
    {
        for (var i = 0; i < 52; i++)
        {
            await Queue.EnqueueAsync(Ask($"Question {i}", "{\"page\":\"private page text\"}"), CancellationToken.None);
            host.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        var first = await GetAsync("/api/agent/jobs");
        var second = await GetAsync("/api/agent/jobs?page=2");
        var one = await GetAsync("/api/agent/jobs/agent_0001");
        using var missing = await browser.Http.GetAsync("/api/agent/jobs/agent_9999");

        Assert.Equal((52, 1, 2, 50), (first.GetProperty("total").GetInt32(), first.GetProperty("page").GetInt32(), first.GetProperty("pages").GetInt32(), first.GetProperty("rows").GetArrayLength()));
        Assert.Equal("agent_0052", first.GetProperty("rows")[0].GetProperty("id").GetString());
        Assert.Equal(["agent_0002", "agent_0001"], second.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("id").GetString()!));
        Assert.Equal(("ask", "queued"), (one.GetProperty("kind").GetString(), one.GetProperty("status").GetString()));
        Assert.DoesNotContain("private page text", first.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("private page text", one.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("No agent job with that ID.", (await missing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Only_a_signed_in_browser_reads_the_agent()
    {
        using var stranger = host.Browser();

        using var status = await stranger.Http.GetAsync("/api/agent/status");
        using var jobs = await stranger.Http.GetAsync("/api/agent/jobs");

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (status.StatusCode, jobs.StatusCode));
    }

    private static AgentRequest Ask(string instructions, string data) =>
        new(AgentJobKind.Ask, instructions, data, "{\"type\":\"object\"}", AgentTools.None);

    private static AgentRequest Search(string data) =>
        new(AgentJobKind.Search, "Search the web", data, AgentRequest.SearchSchema, AgentTools.WebSearch);

    private async Task<JsonElement> GetAsync(string path)
    {
        using var response = await browser.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
