using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fonti.Application.Campaigns;

/// <summary>Runs campaigns inside fonti serve: those the web interface starts or resumes, and those the worker carries on with.</summary>
public interface ICampaignRunner
{
    /// <summary>Whether this process is running the campaign.</summary>
    bool IsRunning(string id);

    /// <summary>Runs the campaign in the background until it ends, stops or <paramref name="cancellationToken"/> pauses it at its checkpoint.</summary>
    /// <param name="resume">Resume it first, as after a crash or a restart.</param>
    /// <returns>False if this process is already running it.</returns>
    bool Start(string id, bool resume, CancellationToken cancellationToken);

    /// <summary>Ends when no campaign runs here, such as before fonti serve stops (L2-051).</summary>
    Task IdleAsync();
}

/// <summary>One task for each campaign this process runs, so that none runs twice here (L2-044).</summary>
public sealed partial class CampaignRunner(IServiceScopeFactory scopes, ILogger<CampaignRunner> log) : ICampaignRunner
{
    private readonly Dictionary<string, Task> running = [];

    public bool IsRunning(string id)
    {
        lock (running)
        {
            return running.TryGetValue(id, out var task) && !task.IsCompleted;
        }
    }

    public bool Start(string id, bool resume, CancellationToken cancellationToken)
    {
        lock (running)
        {
            if (running.TryGetValue(id, out var task) && !task.IsCompleted)
            {
                return false;
            }

            running[id] = RunAsync(id, resume, cancellationToken);
            return true;
        }
    }

    public async Task IdleAsync()
    {
        Task[] all;
        lock (running)
        {
            all = [.. running.Values];
        }

        await Task.WhenAll(all);
    }

    private async Task RunAsync(string id, bool resume, CancellationToken cancellationToken)
    {
        await Task.Yield();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            if (resume)
            {
                var resumed = await scope.ServiceProvider.GetRequiredService<ResumeCampaignHandler>().HandleAsync(id, cancellationToken);
                Resumed(log, id, resumed.StepsDone + 1, resumed.Plan.Count);
            }

            var ended = await scope.ServiceProvider.GetRequiredService<RunCampaignHandler>()
                .RunAsync(id, null, cancellationToken, pauseWhenCancelled: true);
            Ended(log, id, ended.State.ToString(), ended.Ended ?? "");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Paused(log, id);
        }
        catch (Exception problem)
        {
            Failed(log, id, problem);
        }
    }

    [LoggerMessage(LogLevel.Information, "Resumed {Campaign} at step {Step} of {Steps}")]
    private static partial void Resumed(ILogger log, string campaign, int step, int steps);

    [LoggerMessage(LogLevel.Information, "{Campaign} is {State}. {Ended}")]
    private static partial void Ended(ILogger log, string campaign, string state, string ended);

    [LoggerMessage(LogLevel.Information, "{Campaign} paused at its checkpoint as fonti serve stopped")]
    private static partial void Paused(ILogger log, string campaign);

    [LoggerMessage(LogLevel.Error, "{Campaign} could not carry on")]
    private static partial void Failed(ILogger log, string campaign, Exception problem);
}
