using Fonti.Domain.Agents;

namespace Fonti.Application.Agents;

/// <summary>What the agent is given to answer a job: everything Claude Code needs, and no more (L2-093).</summary>
public sealed record AgentWork(string Id, AgentJobKind Kind, string Instructions, string Data, string? Schema, string Tools, string Model)
{
    public static AgentWork Of(AgentJob job, string model) => new(job.Id, job.Kind, job.Instructions, job.Data, job.Schema, job.Tools, model);
}

/// <summary>What the agent found of Claude Code.</summary>
public sealed record ClaudeProbe(bool Found, string? Path, string? Version);

/// <summary>How Claude Code answered a job: JSON in the job's schema and the tokens it used, or why it failed.</summary>
public sealed record AgentAnswer(bool Succeeded, string? Json, string? Reason, long Tokens)
{
    public static AgentAnswer Answered(string json, long tokens) => new(true, json, null, tokens);

    public static AgentAnswer Failed(string reason, long tokens = 0) => new(false, null, reason, tokens);
}

/// <summary>Runs the installed Claude Code for one job (L2-092, L2-093).</summary>
public interface IAgentCliRunner
{
    Task<ClaudeProbe> ProbeAsync(CancellationToken cancellationToken);

    /// <summary>Never throws for what Claude Code does: a missing CLI, a timeout or a bad answer is a failed answer.</summary>
    Task<AgentAnswer> RunAsync(AgentWork work, TimeSpan timeout, CancellationToken cancellationToken);
}

/// <summary>fonti serve's hub, as fonti agent sees it (L2-091). It connects again by itself when it drops.</summary>
public interface IAgentHub : IAsyncDisposable
{
    /// <summary>fonti serve queued a job.</summary>
    event Action? JobAvailable;

    Task StartAsync(CancellationToken cancellationToken);

    Task<AgentWork?> ClaimNextAsync(CancellationToken cancellationToken);

    Task CompleteAsync(string id, string json, long tokens, CancellationToken cancellationToken);

    Task FailAsync(string id, string reason, CancellationToken cancellationToken);

    Task HeartbeatAsync(AgentReport report, CancellationToken cancellationToken);
}

public interface IAgentHubFactory
{
    /// <param name="address">The hub's address, such as https://fonti.local/api/hub.</param>
    /// <param name="token">The agent token from the data folder (L2-094).</param>
    IAgentHub Create(Uri address, string token);
}
