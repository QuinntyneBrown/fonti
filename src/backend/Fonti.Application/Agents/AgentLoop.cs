using Microsoft.Extensions.Logging;

namespace Fonti.Application.Agents;

/// <summary>
/// What fonti agent does until it is stopped (L2-092): it reports its heartbeat every 10 seconds, and
/// takes the oldest job when told one was queued, or every 5 seconds, has Claude Code answer it and
/// reports the answer or why it failed. Only that job fails; the loop goes on.
/// </summary>
public sealed partial class AgentLoop(IAgentCliRunner claude, TimeProvider clock, ILogger<AgentLoop> log)
{
    public static readonly TimeSpan HeartbeatEvery = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(300);

    private readonly SemaphoreSlim wake = new(0);
    private volatile string? current;

    public async Task RunAsync(IAgentHub hub, ClaudeProbe probe, TimeSpan timeout, CancellationToken cancellationToken)
    {
        hub.JobAvailable += Wake;
        try
        {
            var beating = BeatAsync(hub, probe, cancellationToken);
            var working = WorkAsync(hub, timeout, cancellationToken);
            await Task.WhenAll(beating, working);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Ctrl+C, or the agent's service stopping.
        }
        finally
        {
            hub.JobAvailable -= Wake;
        }
    }

    private void Wake()
    {
        if (wake.CurrentCount == 0)
        {
            wake.Release();
        }
    }

    private async Task BeatAsync(IAgentHub hub, ClaudeProbe probe, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await hub.HeartbeatAsync(new AgentReport(probe.Found, probe.Path, probe.Version, current), cancellationToken);
            }
            catch (Exception problem) when (problem is not OperationCanceledException)
            {
                Unreachable(log, problem.Message);
            }

            await Task.Delay(HeartbeatEvery, clock, cancellationToken);
        }
    }

    private async Task WorkAsync(IAgentHub hub, TimeSpan timeout, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            AgentWork? work;
            try
            {
                work = await hub.ClaimNextAsync(cancellationToken);
            }
            catch (Exception problem) when (problem is not OperationCanceledException)
            {
                Unreachable(log, problem.Message);
                work = null;
            }

            if (work is null)
            {
                await Task.WhenAny(wake.WaitAsync(cancellationToken), Task.Delay(LookEvery, clock, cancellationToken));
                cancellationToken.ThrowIfCancellationRequested();
                continue;
            }

            await AnswerAsync(hub, work, timeout, cancellationToken);
        }
    }

    private async Task AnswerAsync(IAgentHub hub, AgentWork work, TimeSpan timeout, CancellationToken cancellationToken)
    {
        current = work.Id;
        AgentAnswer answer;
        try
        {
            answer = await claude.RunAsync(work, timeout, cancellationToken);
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            answer = AgentAnswer.Failed($"The agent could not run Claude Code: {problem.Message}");
        }
        finally
        {
            current = null;
        }

        try
        {
            if (answer.Succeeded)
            {
                await hub.CompleteAsync(work.Id, answer.Json!, answer.Tokens, cancellationToken);
                Answered(log, work.Id, answer.Tokens);
            }
            else
            {
                await hub.FailAsync(work.Id, answer.Reason ?? "Claude Code gave no answer.", cancellationToken);
                Failed(log, work.Id, answer.Reason);
            }
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            // fonti serve fails the job itself if it restarted meanwhile (L2-090).
            Unreachable(log, problem.Message);
        }
    }

    [LoggerMessage(LogLevel.Information, "Answered {Job} with {Tokens} tokens")]
    private static partial void Answered(ILogger log, string job, long tokens);

    [LoggerMessage(LogLevel.Warning, "{Job} failed: {Reason}")]
    private static partial void Failed(ILogger log, string job, string? reason);

    [LoggerMessage(LogLevel.Warning, "fonti serve could not be reached: {Reason}")]
    private static partial void Unreachable(ILogger log, string reason);
}
