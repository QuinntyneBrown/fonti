using Fonti.Application.Campaigns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Worker;

/// <summary>
/// While fonti serve runs, carries on with every campaign that is running but that nothing is
/// running: one a crash, a restart or a stopped fonti serve left behind (L2-044). It looks when it
/// starts and every 30 seconds. A campaign is left alone until it has been silent for two minutes,
/// so one that a terminal is running is never run twice.
/// </summary>
public sealed partial class CampaignWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<CampaignWorker> log) : BackgroundService
{
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

    private readonly Dictionary<string, Task> running = [];

    /// <summary>Starts each interrupted campaign that this worker is not already running.</summary>
    public async Task TickAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var now = clock.GetUtcNow();
        foreach (var campaign in await scope.ServiceProvider.GetRequiredService<ICampaignStore>().ListAsync(cancellationToken))
        {
            lock (running)
            {
                if (!campaign.IsInterrupted(now) || (running.TryGetValue(campaign.Id, out var task) && !task.IsCompleted))
                {
                    continue;
                }

                running[campaign.Id] = RunAsync(campaign.Id, cancellationToken);
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, clock);
        try
        {
            do
            {
                try
                {
                    await TickAsync(stoppingToken);
                }
                catch (Exception problem) when (problem is not OperationCanceledException)
                {
                    LookFailed(log, problem);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        finally
        {
            // Each campaign pauses at its checkpoint before fonti serve ends (L2-051).
            Task[] all;
            lock (running)
            {
                all = [.. running.Values];
            }

            await Task.WhenAll(all);
        }
    }

    private async Task RunAsync(string id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var resumed = await scope.ServiceProvider.GetRequiredService<ResumeCampaignHandler>().HandleAsync(id, cancellationToken);
            Resumed(log, id, resumed.StepsDone + 1, resumed.Plan.Count);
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

    [LoggerMessage(LogLevel.Error, "The look for interrupted campaigns failed")]
    private static partial void LookFailed(ILogger log, Exception problem);
}
