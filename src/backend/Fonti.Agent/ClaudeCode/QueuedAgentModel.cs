using System.Text.Json;
using Fonti.Application.Agents;
using Fonti.Application.Campaigns;
using Fonti.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace Fonti.Agent.ClaudeCode;

/// <summary>
/// Asks the model through the agent's queue (L2-090, L2-096): each question is a job that fonti agent
/// has the installed Claude Code answer, signed in with the owner's own account, with no API key. A
/// web search may use Claude Code's web search and nothing else; any other question no tool (L2-093).
/// It waits for the job to end, told by the queue in this process or reading the catalog every second
/// from another, such as fonti discover in a terminal.
/// </summary>
public sealed partial class QueuedAgentModel(IAgentQueue queue, AgentHeartbeats heartbeats, TimeProvider clock, ILogger<QueuedAgentModel> log) : ILanguageModel
{
    public const string NotRunning = "The Claude Code agent is not running. Install it with node scripts/install.mjs.";

    /// <summary>How often the catalog is read for a job that another process's queue ends.</summary>
    public static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(1);

    /// <summary>The longest Fonti waits for one answer: time in the queue and the agent's own timeout.</summary>
    public static readonly TimeSpan MostWait = TimeSpan.FromMinutes(15);

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(ModelQuestion question, int searches, CancellationToken cancellationToken)
    {
        var instructions = $"""
            {question.Instructions}

            Use web search, at most {searches} searches. Answer with every result your searches returned, each with its URL and title, in "hits".
            """;
        var answer = await AnswerAsync(new AgentRequest(AgentJobKind.Search, instructions, question.Data, AgentRequest.SearchSchema, AgentTools.WebSearch), cancellationToken);
        List<SearchHit> hits = [];
        if (answer.TryGetProperty("hits", out var found) && found.ValueKind == JsonValueKind.Array)
        {
            foreach (var hit in found.EnumerateArray())
            {
                if (hit.ValueKind == JsonValueKind.Object
                    && hit.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String
                    && Uri.TryCreate(url.GetString(), UriKind.Absolute, out var address) && address.Scheme is "http" or "https")
                {
                    var title = hit.TryGetProperty("title", out var named) && named.ValueKind == JsonValueKind.String ? named.GetString()! : address.Host;
                    hits.Add(new SearchHit(address, title));
                }
            }
        }

        return hits;
    }

    public async Task<JsonElement?> AskAsync(ModelQuestion question, CancellationToken cancellationToken)
    {
        var instructions = question.Hard ? $"{question.Instructions}\n\nThink this through carefully before you answer." : question.Instructions;
        return await AnswerAsync(new AgentRequest(AgentJobKind.Ask, instructions, question.Data, question.Schema, AgentTools.None), cancellationToken);
    }

    private async Task<JsonElement> AnswerAsync(AgentRequest request, CancellationToken cancellationToken)
    {
        if (!heartbeats.IsOnline && !await queue.UsesTuttiAsync(cancellationToken))
        {
            throw new ModelException(NotRunning);
        }

        UsageMeter.Current?.BeforeQuestion();
        var ended = new TaskCompletionSource<AgentJob>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? id = null;
        void Watch(AgentJob job)
        {
            if (!job.IsActive && job.Id == Volatile.Read(ref id))
            {
                ended.TrySetResult(job);
            }
        }

        queue.Changed += Watch;
        AgentJob done;
        try
        {
            var job = await queue.EnqueueAsync(request, cancellationToken);
            Volatile.Write(ref id, job.Id);
            done = await WaitAsync(job.Id, ended.Task, cancellationToken);
        }
        finally
        {
            queue.Changed -= Watch;
        }

        UsageMeter.Current?.CountTokens(done.Tokens);
        if (done.Status != AgentJobStatus.Succeeded)
        {
            throw new ModelException($"The Claude Code agent could not answer: {done.Reason}");
        }

        Answered(log, done.Id, done.Tokens);
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(done.Result!);
        }
        catch (JsonException failure)
        {
            throw new ModelException("The Claude Code agent's answer was not JSON.", failure);
        }
    }

    private async Task<AgentJob> WaitAsync(string id, Task<AgentJob> ended, CancellationToken cancellationToken)
    {
        var deadline = clock.GetUtcNow() + MostWait;
        while (true)
        {
            var found = await queue.FindAsync(id, cancellationToken);
            if (found is { IsActive: false })
            {
                return found;
            }

            // Tutti enforces execution time separately. Time spent waiting for a remote
            // computer must not abandon an accepted job or cause a second submission.
            if (found?.Delivery != null) deadline = clock.GetUtcNow() + MostWait;
            if (clock.GetUtcNow() >= deadline)
            {
                await FailQuietlyAsync(id, $"Fonti waited {MostWait.TotalMinutes:0} minutes for an answer.");
                throw new ModelException($"The Claude Code agent did not answer within {MostWait.TotalMinutes:0} minutes.");
            }

            try
            {
                var finished = await Task.WhenAny(ended, Task.Delay(LookEvery, clock, cancellationToken));
                if (finished == ended)
                {
                    return await ended;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                await FailQuietlyAsync(id, "Fonti stopped waiting for it.");
                throw;
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <summary>Nothing waits for the job now, so the agent need not answer it.</summary>
    private async Task FailQuietlyAsync(string id, string reason)
    {
        try
        {
            if (await queue.FindAsync(id, CancellationToken.None) is { Status: AgentJobStatus.Queued, Delivery: null })
            {
                await queue.FailAsync(id, reason, CancellationToken.None);
            }
        }
        catch (Exception problem) when (problem is InvalidOperationException or AgentJobNotFoundException)
        {
            // It ended meanwhile.
        }
    }

    [LoggerMessage(LogLevel.Information, "The Claude Code agent answered {Job} with {Tokens} tokens")]
    private static partial void Answered(ILogger log, string job, long tokens);
}
