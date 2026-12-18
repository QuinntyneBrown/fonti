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
public sealed partial class CampaignWorker(IServiceScopeFactory scopes, ICampaignRunner runner, TimeProvider clock, ILogger<CampaignWorker> log) : BackgroundService
{
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

    /// <summary>Starts each interrupted campaign that this worker is not already running.</summary>
    public async Task TickAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var now = clock.GetUtcNow();
        foreach (var campaign in await scope.ServiceProvider.GetRequiredService<ICampaignStore>().ListAsync(cancellationToken))
        {
            if (campaign.IsInterrupted(now) && !runner.IsRunning(campaign.Id))
            {
                runner.Start(campaign.Id, resume: true, cancellationToken);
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
            await runner.IdleAsync();
        }
    }

    [LoggerMessage(LogLevel.Error, "The look for interrupted campaigns failed")]
    private static partial void LookFailed(ILogger log, Exception problem);
}
