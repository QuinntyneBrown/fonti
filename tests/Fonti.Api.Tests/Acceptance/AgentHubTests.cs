// Acceptance Test
// Traces to: L2-091, L2-092, L2-094, L2-090
// Description: fonti serve keeps an owner-only agent token in the data folder. The agent connects to
// /api/hub with it, is told when a job is queued, takes the oldest with what it needs to answer it,
// and reports the answer, a failure and its heartbeat. A wrong token is refused, and a page may not
// do what only the agent may.

using System.Threading.Channels;
using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class AgentHubTests : IAsyncLifetime
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly Channel<string> told = Channel.CreateUnbounded<string>();
    private WebHost host = null!;
    private HubConnection agent = null!;

    private AgentQueue Queue => host.Services.GetRequiredService<AgentQueue>();

    private string TokenFile => Path.Combine(host.Home, "agent-token");

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        agent = host.AgentHub(File.ReadAllText(TokenFile).Trim());
        agent.On("jobAvailable", () => told.Writer.TryWrite("jobAvailable"));
        await agent.StartAsync().WaitAsync(Patience);
    }

    public async Task DisposeAsync()
    {
        await agent.DisposeAsync();
        await host.DisposeAsync();
    }

    [Fact]
    public void The_token_is_kept_in_the_data_folder_for_the_owner_only()
    {
        Assert.Matches("^[A-Za-z0-9_-]{43}$", File.ReadAllText(TokenFile).Trim());
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(TokenFile));
        }
    }

    [Fact]
    public async Task The_agent_is_told_of_a_job_takes_it_with_what_it_needs_and_reports_the_answer()
    {
        await Queue.EnqueueAsync(new AgentRequest(AgentJobKind.Ask, "Judge the page", "{\"page\":\"Story time\"}", "{\"type\":\"object\"}", AgentTools.None), CancellationToken.None);
        Assert.Equal("jobAvailable", await told.Reader.ReadAsync().AsTask().WaitAsync(Patience));

        var work = await agent.InvokeAsync<AgentWork?>("ClaimNext").WaitAsync(Patience);
        var none = await agent.InvokeAsync<AgentWork?>("ClaimNext").WaitAsync(Patience);
        await agent.InvokeAsync("Complete", work!.Id, "{\"events\":true}", 120L).WaitAsync(Patience);

        Assert.Null(none);
        Assert.Equal(("agent_0001", AgentJobKind.Ask, "Judge the page", "{\"page\":\"Story time\"}", "{\"type\":\"object\"}", ""),
            (work.Id, work.Kind, work.Instructions, work.Data, work.Schema, work.Tools));
        Assert.Equal("claude-sonnet-5-5", work.Model);
        var done = (await Queue.FindAsync("agent_0001", CancellationToken.None))!;
        Assert.Equal((AgentJobStatus.Succeeded, "{\"events\":true}"), (done.Status, done.Result));
    }

    [Fact]
    public async Task The_agent_reports_a_failure_and_its_heartbeat()
    {
        await Queue.EnqueueAsync(new AgentRequest(AgentJobKind.Search, "Search", "prenatal classes", AgentRequest.SearchSchema, AgentTools.WebSearch), CancellationToken.None);
        var work = await agent.InvokeAsync<AgentWork?>("ClaimNext").WaitAsync(Patience);

        await agent.InvokeAsync("Heartbeat", new AgentReport(true, "/Users/owner/.local/bin/claude", "2.1.353 (Claude Code)", work!.Id)).WaitAsync(Patience);
        await agent.InvokeAsync("Fail", work.Id, "Claude Code took longer than 300 seconds").WaitAsync(Patience);

        var failed = (await Queue.FindAsync(work.Id, CancellationToken.None))!;
        Assert.Equal((AgentJobStatus.Failed, "Claude Code took longer than 300 seconds"), (failed.Status, failed.Reason));
        var heartbeats = host.Services.GetRequiredService<AgentHeartbeats>();
        Assert.True(heartbeats.IsOnline);
        Assert.Equal("2.1.353 (Claude Code)", heartbeats.Last!.Value.Report.ClaudeVersion);
        Assert.Equal("WebSearch", work.Tools);
    }

    [Fact]
    public async Task A_wrong_token_is_refused()
    {
        await using var stranger = host.AgentHub("not-the-token");

        await Assert.ThrowsAnyAsync<Exception>(() => stranger.StartAsync().WaitAsync(Patience));
    }

    [Fact]
    public async Task A_page_may_not_take_or_report_jobs()
    {
        using var browser = host.Browser();
        await host.SignInAsync(browser);
        await using var page = host.Hub(browser.Jar.Cookies);
        await page.StartAsync().WaitAsync(Patience);
        await Queue.EnqueueAsync(new AgentRequest(AgentJobKind.Ask, "Judge", "{}", "{}", AgentTools.None), CancellationToken.None);

        await Assert.ThrowsAnyAsync<Exception>(() => page.InvokeAsync<AgentWork?>("ClaimNext").WaitAsync(Patience));
        await Assert.ThrowsAnyAsync<Exception>(() => page.InvokeAsync("Heartbeat", new AgentReport(true, null, null, null)).WaitAsync(Patience));

        Assert.Equal(AgentJobStatus.Queued, (await Queue.FindAsync("agent_0001", CancellationToken.None))!.Status);
        Assert.False(host.Services.GetRequiredService<AgentHeartbeats>().IsOnline);
    }
}
