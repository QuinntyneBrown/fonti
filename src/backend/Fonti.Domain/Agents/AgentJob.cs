namespace Fonti.Domain.Agents;

/// <summary>What a job asks of the agent.</summary>
public enum AgentJobKind
{
    /// <summary>Search the web and give every result.</summary>
    Search,

    /// <summary>Answer a question in its schema.</summary>
    Ask,
}

/// <summary>How a job stands, or how it ended.</summary>
public enum AgentJobStatus
{
    Queued,
    Running,
    Succeeded,
    Failed,
}

/// <summary>
/// One question for the language model, kept in the catalog until the installed agent answers it
/// (L2-090). Its data can hold text from the web, so it is never shown, only its kind and status.
/// </summary>
public sealed class AgentJob(AgentJobKind kind, string instructions, string data, string? schema, string tools, string hash, DateTimeOffset queuedAt)
{
    /// <summary>The most a reason may hold.</summary>
    public const int MostReason = 4000;

    /// <summary>Counted up by the catalog, so that two jobs queued together never share an ID.</summary>
    public int Number { get; private set; }

    public string Id => $"agent_{Number:0000}";

    public AgentJobKind Kind { get; } = kind;

    public AgentJobStatus Status { get; private set; } = AgentJobStatus.Queued;

    /// <summary>What Fonti tells the model to do. It never holds text from the web.</summary>
    public string Instructions { get; } = instructions;

    /// <summary>Everything the instructions are about, text from the web included.</summary>
    public string Data { get; } = data;

    /// <summary>The JSON Schema of the answer.</summary>
    public string? Schema { get; } = schema;

    /// <summary>The tools the agent may use, by name, separated by commas. Empty for none (L2-093).</summary>
    public string Tools { get; } = tools;

    /// <summary>The hash of everything above, which finds the same question asked again.</summary>
    public string Hash { get; } = hash;

    public int Attempts { get; private set; }

    public DateTimeOffset QueuedAt { get; } = queuedAt;

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>The agent's answer, as JSON.</summary>
    public string? Result { get; private set; }

    public string? Reason { get; private set; }

    /// <summary>The tokens Claude Code used for the answer, which count against the day's limit (L2-047).</summary>
    public long Tokens { get; private set; }

    public bool IsActive => Status is AgentJobStatus.Queued or AgentJobStatus.Running;

    public TuttiDelivery? Delivery { get; private set; }

    public bool FellBack { get; private set; }

    public void Route(TuttiDelivery delivery) => Delivery = delivery;

    public void FallBack()
    {
        if (Delivery is not { SubmittedAt: null } || Status != AgentJobStatus.Queued)
        {
            throw new InvalidOperationException("Only unsubmitted work can run here.");
        }

        Delivery = null;
        FellBack = true;
    }

    public void Claim(DateTimeOffset at)
    {
        if (Status != AgentJobStatus.Queued)
        {
            throw new InvalidOperationException($"Job {Id} is {Status}, not queued.");
        }

        Status = AgentJobStatus.Running;
        Attempts++;
        StartedAt = at;
    }

    public void Succeed(string result, DateTimeOffset at, long tokens = 0)
    {
        Result = result;
        Tokens = tokens;
        End(AgentJobStatus.Succeeded, at);
    }

    public void Fail(string reason, DateTimeOffset at, long tokens = 0)
    {
        Tokens = tokens;
        Reason = reason.Length > MostReason ? reason[..MostReason] : reason;
        End(AgentJobStatus.Failed, at);
    }

    private void End(AgentJobStatus status, DateTimeOffset at)
    {
        if (!IsActive)
        {
            throw new InvalidOperationException($"Job {Id} has already ended.");
        }

        Status = status;
        EndedAt = at;
    }
}

/// <summary>Immutable checkpoint. Null on a local job. Never contains credentials.</summary>
public sealed record TuttiDelivery(string Address, string Key, bool AllowFallback,
    string? ClientId = null, DateTimeOffset? SubmittedAt = null, int? Port = null,
    Guid? RemoteId = null, string? Cursor = null);
