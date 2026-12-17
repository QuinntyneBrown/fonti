namespace Fonti.Domain.Runs;

/// <summary>What a run did.</summary>
public enum RunKind
{
    Discovery,
    Job,
    Import,
}

/// <summary>How a run stands, or how it ended.</summary>
public enum RunResult
{
    Queued,
    Running,
    Succeeded,
    NothingNew,
    Failed,
    Cancelled,
}

/// <summary>The record one discovery, job or import leaves (L2-036).</summary>
public sealed class Run(RunKind kind, string? sourceId, string? topic, DateTimeOffset startedAt)
{
    /// <summary>Counted up by the catalog, so that two runs starting together never share an ID.</summary>
    public int Number { get; private set; }

    public string Id => $"run_{Number:0000}";

    public RunKind Kind { get; } = kind;

    public string? SourceId { get; } = sourceId;

    public string? Topic { get; } = topic;

    public DateTimeOffset StartedAt { get; } = startedAt;

    public DateTimeOffset? EndedAt { get; private set; }

    public RunResult Result { get; private set; } = RunResult.Running;

    /// <summary>Candidates found, or events written or imported.</summary>
    public int Count { get; private set; }

    /// <summary>The HTTP requests it sent.</summary>
    public int Requests { get; private set; }

    public string? OutputPath { get; private set; }

    public string? Error { get; private set; }

    /// <summary>The job stopped at its limit before it read every item (L2-015).</summary>
    public bool Truncated { get; private set; }

    /// <summary>How many items were not written, by reason (L2-050).</summary>
    public IReadOnlyDictionary<string, int> LeftOut { get; private set; } = new Dictionary<string, int>();

    /// <summary>Values left out because they broke Oggio's rules: the item's key, the field and the rule (L2-020).</summary>
    public IReadOnlyList<string> Notes { get; private set; } = [];

    public void Succeed(
        int count, string? outputPath, int requests, DateTimeOffset at, bool truncated = false,
        IReadOnlyDictionary<string, int>? leftOut = null, IReadOnlyList<string>? notes = null)
    {
        Count = count;
        OutputPath = outputPath;
        Truncated = truncated;
        LeftOut = leftOut ?? new Dictionary<string, int>();
        Notes = notes ?? [];
        End(count > 0 ? RunResult.Succeeded : RunResult.NothingNew, requests, at);
    }

    /// <summary>The error must have its secrets masked already.</summary>
    public void Fail(string error, int requests, DateTimeOffset at)
    {
        Error = error;
        End(RunResult.Failed, requests, at);
    }

    public void Cancel(int requests, DateTimeOffset at) => End(RunResult.Cancelled, requests, at);

    private void End(RunResult result, int requests, DateTimeOffset at)
    {
        if (EndedAt is not null)
        {
            throw new InvalidOperationException($"{Id} has already ended.");
        }

        Result = result;
        Requests = requests;
        EndedAt = at;
    }
}
