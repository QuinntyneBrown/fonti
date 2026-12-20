using Fonti.Domain.Agents;

namespace Fonti.Application.Agents;

/// <summary>Keeps agent jobs in the catalog (L2-090).</summary>
public interface IAgentJobStore
{
    Task AddAsync(AgentJob job, CancellationToken cancellationToken);

    Task<AgentJob?> FindAsync(int number, CancellationToken cancellationToken);

    /// <summary>The queued or running job with this hash, if there is one.</summary>
    Task<AgentJob?> FindActiveAsync(string hash, CancellationToken cancellationToken);

    /// <summary>The queued job that was queued first.</summary>
    Task<AgentJob?> OldestQueuedAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AgentJob>> RunningAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AgentJob>> PendingRemoteAsync(CancellationToken cancellationToken);

    Task UpdateAsync(AgentJob job, CancellationToken cancellationToken);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<AgentJob>> ListAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(AgentJobStatus? status, CancellationToken cancellationToken);
}
