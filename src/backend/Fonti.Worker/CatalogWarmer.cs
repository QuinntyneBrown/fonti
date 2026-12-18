using Fonti.Application.Sources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Worker;

/// <summary>
/// While fonti serve runs, keeps the catalog's snapshot read, so that the Sources screen shows its
/// first rows within a second even with 10,000 sources (L2-076). A read costs nothing while the
/// snapshot is current: it reads the catalog again only after a change, or once a minute.
/// </summary>
public sealed class CatalogWarmer(IServiceScopeFactory scopes, TimeProvider clock, ILogger<CatalogWarmer> log) : BackgroundService
{
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

    public async Task WarmAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SourceCatalog>().ReadAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, clock);
        do
        {
            try
            {
                await WarmAsync(stoppingToken);
            }
            catch (Exception problem) when (problem is not OperationCanceledException)
            {
                // A locked catalog only means the next screen reads it itself.
                log.LogWarning(problem, "Reading the catalog ahead failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
