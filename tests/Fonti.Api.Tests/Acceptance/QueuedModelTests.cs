// Acceptance Test
// Traces to: L2-090, L2-093, L2-096, L2-047
// Description: Fonti asks the model through the agent's queue. A question is a job that the agent
// connected to /api/hub takes and answers: a web search with Claude Code's web search only, any other
// question with no tool. The answer comes back to the one who asked, with the tokens it used counted
// against the day's limit, also in another process that reads the catalog, as fonti discover does.
// A failed job fails the question with its reason, and with no agent online it fails at once.

using System.Text.Json;
using System.Threading.Channels;
using Fonti.Agent;
using Fonti.Agent.ClaudeCode;
using Fonti.Application.Agents;
using Fonti.Application.Campaigns;
using Fonti.Domain.Agents;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class QueuedModelTests : IAsyncLifetime
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly Channel<AgentWork> taken = Channel.CreateUnbounded<AgentWork>();
    private WebHost host = null!;
    private HubConnection agent = null!;

    /// <summary>How the fake agent answers each job: JSON and tokens, or a reason it failed.</summary>
    private Func<AgentWork, (string? Json, string? Reason, long Tokens)> answer = _ => ("{\"events\":true}", null, 120);

    private QueuedAgentModel Model => ActivatorUtilities.CreateInstance<QueuedAgentModel>(host.Services);

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        agent = host.AgentHub(File.ReadAllText(Path.Combine(host.Home, "agent-token")).Trim());
        agent.On("jobAvailable", () => _ = TakeAsync());
        await agent.StartAsync().WaitAsync(Patience);
        await agent.InvokeAsync("Heartbeat", new AgentReport(true, "/Users/owner/.local/bin/claude", "2.1.353 (Claude Code)", null)).WaitAsync(Patience);
    }

    public async Task DisposeAsync()
    {
        await agent.DisposeAsync();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task A_question_is_a_job_with_no_tools_and_its_answer_comes_back_with_its_tokens_counted()
    {
        var meter = new UsageMeter(10, 10_000);

        var result = await Task.Run(async () =>
        {
            UsageMeter.Use(meter);
            return await Model.AskAsync(new ModelQuestion("Judge the page", "{\"page\":\"Story time\"}", "{\"type\":\"object\"}"), CancellationToken.None);
        }).WaitAsync(Patience);

        Assert.Equal("{\"events\":true}", result!.Value.GetRawText());
        var work = await taken.Reader.ReadAsync().AsTask().WaitAsync(Patience);
        Assert.Equal((AgentJobKind.Ask, AgentTools.None, "{\"page\":\"Story time\"}", "{\"type\":\"object\"}"), (work.Kind, work.Tools, work.Data, work.Schema));
        Assert.StartsWith("Judge the page", work.Instructions, StringComparison.Ordinal);
        Assert.Equal(120L, meter.Tokens);
    }

    [Fact]
    public async Task A_web_search_may_use_web_search_only_and_gives_every_hit()
    {
        answer = _ => ("""{"hits":[{"url":"https://www.toronto.ca/explore-enjoy/parks-recreation/","title":"Parks"},{"url":"javascript:alert(1)","title":"Bad"},{"url":"https://www.tpl.ca/programs","title":"Library programs"}]}""", null, 300);

        var hits = await Model.SearchAsync(new ModelQuestion("Find event calendars", "prenatal classes Toronto"), 5, CancellationToken.None).WaitAsync(Patience);

        Assert.Equal(["https://www.toronto.ca/explore-enjoy/parks-recreation/", "https://www.tpl.ca/programs"], hits.Select(h => h.Url.AbsoluteUri));
        Assert.Equal("Library programs", hits[1].Title);
        var work = await taken.Reader.ReadAsync().AsTask().WaitAsync(Patience);
        Assert.Equal((AgentJobKind.Search, AgentTools.WebSearch, AgentRequest.SearchSchema), (work.Kind, work.Tools, work.Schema));
        Assert.Contains("at most 5 searches", work.Instructions, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_job_that_fails_fails_the_question_with_its_reason()
    {
        answer = _ => (null, "Claude Code took longer than 300 seconds.", 0);

        var failure = await Assert.ThrowsAsync<ModelException>(() =>
            Model.AskAsync(new ModelQuestion("Judge", "{}", "{\"type\":\"object\"}"), CancellationToken.None).WaitAsync(Patience));

        Assert.Equal("The Claude Code agent could not answer: Claude Code took longer than 300 seconds.", failure.Message);
    }

    [Fact]
    public async Task With_no_agent_online_it_fails_at_once_and_queues_nothing()
    {
        host.Clock.Advance(AgentHeartbeats.Online);

        var failure = await Assert.ThrowsAsync<ModelException>(() =>
            Model.AskAsync(new ModelQuestion("Judge", "{}", "{\"type\":\"object\"}"), CancellationToken.None));

        Assert.Equal("The Claude Code agent is not running. Install it with node scripts/install.mjs.", failure.Message);
        Assert.Equal(0, (await host.Services.GetRequiredService<AgentQueue>().ListAsync(1, CancellationToken.None)).Total);
    }

    [Fact]
    public async Task Another_process_sees_the_agent_online_and_its_answer_through_the_data_folder_and_the_catalog()
    {
        // As fonti discover in a terminal: its own queue and heartbeats over the same catalog and data folder.
        var queue = new AgentQueue(host.Services.GetRequiredService<IAgentJobStore>(), host.Clock);
        var heartbeats = new AgentHeartbeats(host.Clock, host.Services.GetRequiredService<IAgentHeartbeatStore>());
        var model = new QueuedAgentModel(queue, heartbeats, host.Clock, Microsoft.Extensions.Logging.Abstractions.NullLogger<QueuedAgentModel>.Instance);
        var meter = new UsageMeter(10, 10_000);

        var asking = Task.Run(async () =>
        {
            UsageMeter.Use(meter);
            return await model.AskAsync(new ModelQuestion("Judge the page", "{}", "{\"type\":\"object\"}"), CancellationToken.None);
        });
        var served = host.Services.GetRequiredService<AgentQueue>();
        while ((await served.CountAsync(CancellationToken.None)).Queued == 0)
        {
            Assert.False(asking.IsCompleted);
            await Task.Yield();
        }

        await TakeAsync().WaitAsync(Patience);
        for (var step = 0; !asking.IsCompleted && step < 100; step++)
        {
            host.Clock.Advance(QueuedAgentModel.LookEvery);
            await Task.WhenAny(asking, Task.Delay(10));
        }

        Assert.Equal(JsonValueKind.True, (await asking)!.Value.GetProperty("events").ValueKind);
        Assert.Equal(120L, meter.Tokens);
    }

    /// <summary>The fake agent takes the next job, if any, and answers it as <see cref="answer"/> says.</summary>
    private async Task TakeAsync()
    {
        while (await agent.InvokeAsync<AgentWork?>("ClaimNext") is { } work)
        {
            taken.Writer.TryWrite(work);
            var (json, reason, tokens) = answer(work);
            if (json is not null)
            {
                await agent.InvokeAsync("Complete", work.Id, json, tokens);
            }
            else
            {
                await agent.InvokeAsync("Fail", work.Id, reason);
            }
        }
    }
}
