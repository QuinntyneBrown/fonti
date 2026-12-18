using Fonti.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Worker;

public static class WorkerServices
{
    /// <summary>Registers the scheduler, the campaign worker, the catalog warmer and the commands they run. fonti serve hosts them.</summary>
    public static IServiceCollection AddFontiWorker(this IServiceCollection services) =>
        services.AddFontiApplication().AddHostedService<Scheduler>().AddHostedService<CampaignWorker>().AddHostedService<CatalogWarmer>();
}
