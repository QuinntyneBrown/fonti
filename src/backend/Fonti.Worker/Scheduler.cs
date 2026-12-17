using Fonti.Application.Runs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Worker;

/// <summary>
/// While fonti serve runs, checks every minute for approved sources whose interval has passed and
/// runs them as one batch (L2-018). One check ends before the next begins.
/// </summary>
public sealed class Scheduler(IServiceScopeFactory scopes, TimeProvider clock, ILogger<Scheduler> log) : BackgroundService
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(1);

    /// <summary>Runs the sources that are due now.</summary>
    public async Task TickAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var report = await scope.ServiceProvider.GetRequiredService<RunBatchHandler>().HandleAsync(new RunBatch(null, Due: true), cancellationToken);
        foreach (var (source, outcome) in report.Entries)
        {
            log.LogInformation("Scheduled run of {Source}: {Result}, {Count} events. {Error}", source.Id, outcome.Result, outcome.Count, outcome.Error);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, clock);
        do
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception problem) when (problem is not OperationCanceledException)
            {
                // One bad check, such as a locked catalog, must not stop the schedule.
                log.LogError(problem, "The scheduled check failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
