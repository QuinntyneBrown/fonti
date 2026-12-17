using Fonti.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Worker;

public static class WorkerServices
{
    /// <summary>Registers the scheduler and the commands it runs. fonti serve hosts them.</summary>
    public static IServiceCollection AddFontiWorker(this IServiceCollection services) =>
        services.AddFontiApplication().AddHostedService<Scheduler>();
}
