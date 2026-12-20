using Fonti.Domain.Agents;

namespace Fonti.Application.Agents;

/// <summary>
/// The agent's job queue (L2-090). Only fonti serve holds it, so one lock is enough to make sure two
/// claims never get the same job and a question asked twice makes one job.
/// </summary>
public interface IAgentQueue
{
    event Action<AgentJob>? Changed;
    Task<AgentJob> EnqueueAsync(AgentRequest request, CancellationToken cancellationToken);
    Task<AgentJob?> FindAsync(string id, CancellationToken cancellationToken);
    Task<AgentJob> FailAsync(string id, string reason, CancellationToken cancellationToken);
    Task<bool> UsesTuttiAsync(CancellationToken cancellationToken);
}

public sealed class AgentQueue(IAgentJobStore store, TimeProvider clock, Settings.ISettingsStore? settings = null) : IAgentQueue
{
    public async Task<bool> UsesTuttiAsync(CancellationToken cancellationToken) =>
        settings != null && (await settings.LoadAsync(cancellationToken)).AgentQueue == "tutti";

    public const string Restarted = "Stopped by a restart";

    private readonly SemaphoreSlim gate = new(1, 1);

    /// <summary>A job was queued, or changed status.</summary>
    public event Action<AgentJob>? Changed;

    /// <summary>A job succeeded or failed, with the tokens its answer used.</summary>
    public event Action<AgentJob, long>? Ended;

    public async Task<AgentJob> EnqueueAsync(AgentRequest request, CancellationToken cancellationToken)
    {
        var hash = request.Hash();
        await gate.WaitAsync(cancellationToken);
        AgentJob job;
        try
        {
            if (await store.FindActiveAsync(hash, cancellationToken) is { } active)
            {
                return active;
            }

            job = new AgentJob(request.Kind, request.Instructions, request.Data, request.Schema, request.Tools, hash, clock.GetUtcNow());
            if (settings != null && await settings.LoadAsync(cancellationToken) is { AgentQueue: "tutti" } config)
            {
                job.Route(new TuttiDelivery(config.TuttiAddress, Guid.NewGuid().ToString("N"), config.TuttiFallback == "here"));
            }

            await store.AddAsync(job, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke(job);
        return job;
    }

    /// <summary>The oldest queued job, now running, or null if none is queued.</summary>
    public async Task<AgentJob?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        AgentJob? job;
        try
        {
            job = await store.OldestQueuedAsync(cancellationToken);
            if (job is null)
            {
                return null;
            }

            job.Claim(clock.GetUtcNow());
            await store.UpdateAsync(job, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke(job);
        return job;
    }

    public Task<AgentJob> SucceedAsync(string id, string result, CancellationToken cancellationToken, long tokens = 0) =>
        EndAsync(id, job => job.Succeed(result, clock.GetUtcNow(), tokens), cancellationToken, tokens);

    public Task<AgentJob> FailAsync(string id, string reason, CancellationToken cancellationToken) =>
        EndAsync(id, job => job.Fail(reason, clock.GetUtcNow()), cancellationToken);

    /// <summary>Fails the jobs a stopped fonti serve left running: nothing is waiting for them now.</summary>
    public async Task RecoverInterruptedAsync(CancellationToken cancellationToken)
    {
        foreach (var job in await store.RunningAsync(cancellationToken))
        {
            if (job.Delivery != null) continue;
            job.Fail(Restarted, clock.GetUtcNow());
            await store.UpdateAsync(job, cancellationToken);
        }
    }

    // A callback, a stream event and a retry can race. Re-read under the local claim lock
    // and discard a stale checkpoint, including any transition after a terminal event.
    public async Task<AgentJob?> UpdateRemoteAsync(AgentJob expected, Action<AgentJob> change, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        AgentJob job;
        bool notify;
        try
        {
            if (await FindAsync(expected.Id, cancellationToken) is not { IsActive: true, Delivery: not null } active
                || active.Delivery != expected.Delivery) return null;
            job = active;
            var status = job.Status;
            change(job);
            notify = job.Status != status || job.Delivery == null;
            await store.UpdateAsync(job, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        if (notify) Changed?.Invoke(job);
        if (!job.IsActive) Ended?.Invoke(job, 0);
        return job;
    }

    public async Task<AgentJob?> FindAsync(string id, CancellationToken cancellationToken) =>
        Number(id) is { } number ? await store.FindAsync(number, cancellationToken) : null;

    public async Task<AgentJobPage> ListAsync(int page, CancellationToken cancellationToken)
    {
        const int PageSize = 50;
        var total = await store.CountAsync(null, cancellationToken);
        var pages = Math.Max(1, (total + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 1, pages);
        var rows = await store.ListAsync((page - 1) * PageSize, PageSize, cancellationToken);
        return new AgentJobPage(total, page, pages, [.. rows.Select(AgentJobView.Of)]);
    }

    public async Task<(int Queued, int Running)> CountAsync(CancellationToken cancellationToken) =>
        (await store.CountAsync(AgentJobStatus.Queued, cancellationToken), await store.CountAsync(AgentJobStatus.Running, cancellationToken));

    private async Task<AgentJob> EndAsync(string id, Action<AgentJob> end, CancellationToken cancellationToken, long tokens = 0)
    {
        await gate.WaitAsync(cancellationToken);
        AgentJob job;
        try
        {
            job = await FindAsync(id, cancellationToken) ?? throw new AgentJobNotFoundException();
            if (job.Delivery != null) throw new InvalidOperationException("Only Tutti can answer this job.");
            end(job);
            await store.UpdateAsync(job, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        Changed?.Invoke(job);
        Ended?.Invoke(job, tokens);
        return job;
    }

    private static int? Number(string id) =>
        id.StartsWith("agent_", StringComparison.Ordinal)
        && int.TryParse(id.AsSpan(6), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
}

public sealed class AgentJobNotFoundException() : NotFoundException("No agent job with that ID.");

/// <summary>A job as the owner sees it: never its data, which can hold text from the web.</summary>
public sealed record AgentJobView(
    string Id, AgentJobKind Kind, AgentJobStatus Status, int Attempts, DateTimeOffset QueuedAt, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string? Summary,
    string Destination, string? Executor, bool FellBack)
{
    /// <summary>The most of a result or reason shown.</summary>
    public const int MostSummary = 200;

    public static AgentJobView Of(AgentJob job) =>
        new(job.Id, job.Kind, job.Status, job.Attempts, job.QueuedAt, job.StartedAt, job.EndedAt, Shorten(job.Reason ?? job.Result),
            job.Delivery == null ? "Here" : "Tutti", job.StartedAt == null ? null : job.Delivery == null ? "Here" : "Tutti", job.FellBack);

    private static string? Shorten(string? text) => text is null || text.Length <= MostSummary ? text : string.Concat(text.AsSpan(0, MostSummary - 1), "…");
}

public sealed record AgentJobPage(int Total, int Page, int Pages, IReadOnlyList<AgentJobView> Rows);
