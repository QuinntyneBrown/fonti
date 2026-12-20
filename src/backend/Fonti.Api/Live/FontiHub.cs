using Fonti.Application.Agents;
using Fonti.Application.Settings;
using Microsoft.AspNetCore.SignalR;

namespace Fonti.Api.Live;

/// <summary>
/// The one live connection, at /api/hub over WebSockets (L2-091). A page that RequestGuard let in is
/// told what changed ("changed" with "source", "job" or "campaign"), each agent job's status ("job")
/// and that fonti serve is stopping ("stopping"). fonti agent, let in by its token, is told when a job
/// is queued ("jobAvailable") and takes, answers and fails jobs, and reports its heartbeat. A page may
/// call nothing.
/// </summary>
public sealed class FontiHub(AgentQueue queue, AgentHeartbeats heartbeats, ISettingsStore settings) : Hub
{
    public const string Path = "/api/hub";

    public const string Pages = "pages";

    public const string Agents = "agents";

    /// <summary>Set by RequestGuard on a connection that showed the agent token.</summary>
    public const string AgentItem = "fonti-agent";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, IsAgent ? Agents : Pages);
        await base.OnConnectedAsync();
    }

    public async Task<AgentWork?> ClaimNext()
    {
        Agent();
        var job = await queue.ClaimNextAsync(Context.ConnectionAborted);
        return job is null ? null : AgentWork.Of(job, (await settings.LoadAsync(Context.ConnectionAborted)).Model);
    }

    public async Task Complete(string id, string json, long tokens)
    {
        Agent();
        await queue.SucceedAsync(id, json, Context.ConnectionAborted, tokens);
    }

    public async Task Fail(string id, string reason)
    {
        Agent();
        await queue.FailAsync(id, reason, Context.ConnectionAborted);
    }

    public void Heartbeat(AgentReport report)
    {
        Agent();
        heartbeats.Report(report);
    }

    private bool IsAgent => Context.GetHttpContext()?.Items[AgentItem] is true;

    private void Agent()
    {
        if (!IsAgent)
        {
            throw new HubException("Only fonti agent may do this.");
        }
    }
}
