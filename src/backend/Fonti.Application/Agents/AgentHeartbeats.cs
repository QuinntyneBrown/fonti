namespace Fonti.Application.Agents;

/// <summary>What the agent says of itself in each heartbeat (L2-092).</summary>
public sealed record AgentReport(bool ClaudeFound, string? ClaudePath, string? ClaudeVersion, string? CurrentJob);

/// <summary>Keeps the agent's last heartbeat where every Fonti process can read it, such as fonti discover in a terminal.</summary>
public interface IAgentHeartbeatStore
{
    void Save(AgentReport report, DateTimeOffset at);

    (AgentReport Report, DateTimeOffset At)? Load();
}

/// <summary>The agent's last heartbeat. It is online while that is less than 35 seconds old.</summary>
public sealed class AgentHeartbeats(TimeProvider clock, IAgentHeartbeatStore? store = null)
{
    public static readonly TimeSpan Online = TimeSpan.FromSeconds(35);

    private (AgentReport Report, DateTimeOffset At)? last;

    public void Report(AgentReport report)
    {
        var at = clock.GetUtcNow();
        last = (report, at);
        store?.Save(report, at);
    }

    public bool IsOnline => Last is { } beat && clock.GetUtcNow() - beat.At < Online;

    /// <summary>The heartbeat this process heard, or else the one fonti serve heard.</summary>
    public (AgentReport Report, DateTimeOffset At)? Last => last ?? store?.Load();
}

/// <summary>The agent and its jobs, for Settings (L2-090, L2-097).</summary>
public sealed record AgentStatus(
    bool Online, DateTimeOffset? LastSeen, bool ClaudeFound, string? ClaudePath, string? ClaudeVersion, string? CurrentJob, int Queued, int Running,
    string AgentQueue, string TuttiAddress, string TuttiFallback, string? TuttiStatus, AgentJobView? RemoteJob);

public sealed class AgentStatusQuery(AgentQueue queue, AgentHeartbeats heartbeats, Settings.ISettingsStore settings, ITuttiClient tutti, IAgentJobStore jobs)
{
    public async Task<AgentStatus> ReadAsync(CancellationToken cancellationToken)
    {
        var (queued, running) = await queue.CountAsync(cancellationToken);
        var online = heartbeats.IsOnline;
        var last = heartbeats.Last;
        var report = online ? last?.Report : null;
        var config = await settings.LoadAsync(cancellationToken);
        var status = config.AgentQueue == "tutti" ? (await tutti.ProbeAsync(config.TuttiAddress, cancellationToken)).Status : null;
        var remote = queued + running == 0 ? null : (await jobs.PendingRemoteAsync(cancellationToken))
            .OrderByDescending(j => j.Status == Domain.Agents.AgentJobStatus.Running).FirstOrDefault();
        return new AgentStatus(online, last?.At, report?.ClaudeFound ?? false, report?.ClaudePath, report?.ClaudeVersion, report?.CurrentJob, queued, running,
            config.AgentQueue, config.TuttiAddress, config.TuttiFallback, status, remote == null ? null : AgentJobView.Of(remote));
    }
}
