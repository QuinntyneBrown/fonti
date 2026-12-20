using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps agent jobs in the catalog (L2-090).</summary>
public sealed class CatalogAgentJobStore(IDbContextFactory<CatalogContext> catalogs) : IAgentJobStore
{
    public async Task AddAsync(AgentJob job, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        catalog.AgentJobs.Add(job);
        await catalog.SaveChangesAsync(cancellationToken);
    }

    public async Task<AgentJob?> FindAsync(int number, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.AgentJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Number == number, cancellationToken);
    }

    public async Task<AgentJob?> FindActiveAsync(string hash, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.AgentJobs.AsNoTracking()
            .Where(j => j.Hash == hash && (j.Status == AgentJobStatus.Queued || j.Status == AgentJobStatus.Running))
            .OrderBy(j => j.Number).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AgentJob?> OldestQueuedAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.AgentJobs.AsNoTracking().Where(j => j.Status == AgentJobStatus.Queued && j.Delivery == null)
            .OrderBy(j => j.Number).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentJob>> RunningAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.AgentJobs.AsNoTracking().Where(j => j.Status == AgentJobStatus.Running).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentJob>> PendingRemoteAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.AgentJobs.AsNoTracking()
            .Where(j => j.Delivery != null && (j.Status == AgentJobStatus.Queued || j.Status == AgentJobStatus.Running))
            .OrderBy(j => j.Number).ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(AgentJob job, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        catalog.AgentJobs.Update(job);
        await catalog.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentJob>> ListAsync(int skip, int take, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.AgentJobs.AsNoTracking().OrderByDescending(j => j.Number).Skip(skip).Take(take).ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(AgentJobStatus? status, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var jobs = catalog.AgentJobs.AsNoTracking();
        return await (status is { } wanted ? jobs.Where(j => j.Status == wanted) : jobs).CountAsync(cancellationToken);
    }
}
