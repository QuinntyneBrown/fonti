namespace Fonti.Application.Agents;

/// <summary>What the agent says of itself in each heartbeat (L2-092).</summary>
public sealed record AgentReport(bool ClaudeFound, string? ClaudePath, string? ClaudeVersion, string? CurrentJob);

/// <summary>The agent's last heartbeat. It is online while that is less than 35 seconds old.</summary>
public sealed class AgentHeartbeats(TimeProvider clock)
{
    public static readonly TimeSpan Online = TimeSpan.FromSeconds(35);

    private (AgentReport Report, DateTimeOffset At)? last;

    public void Report(AgentReport report) => last = (report, clock.GetUtcNow());

    public bool IsOnline => last is { } beat && clock.GetUtcNow() - beat.At < Online;

    public (AgentReport Report, DateTimeOffset At)? Last => last;
}

/// <summary>The agent and its jobs, for Settings (L2-090, L2-097).</summary>
public sealed record AgentStatus(
    bool Online, DateTimeOffset? LastSeen, bool ClaudeFound, string? ClaudePath, string? ClaudeVersion, string? CurrentJob, int Queued, int Running);

public sealed class AgentStatusQuery(AgentQueue queue, AgentHeartbeats heartbeats)
{
    public async Task<AgentStatus> ReadAsync(CancellationToken cancellationToken)
    {
        var (queued, running) = await queue.CountAsync(cancellationToken);
        var online = heartbeats.IsOnline;
        var last = heartbeats.Last;
        var report = online ? last?.Report : null;
        return new AgentStatus(online, last?.At, report?.ClaudeFound ?? false, report?.ClaudePath, report?.ClaudeVersion, report?.CurrentJob, queued, running);
    }
}
