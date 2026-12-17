using Fonti.Agent.Adapters;
using Fonti.Agent.Claude;
using Fonti.Agent.Events;
using Fonti.Application.Events;
using Fonti.Application.Adapters;
using Fonti.Agent.Discovery;
using Fonti.Application.Discovery;
using Fonti.Application.Secrets;
using Fonti.Application.Settings;
using Fonti.Application.Sources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fonti.Agent;

public static class AgentServices
{
    /// <summary>Registers the discovery agent and the language model it asks.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="transport">Makes what carries requests to the language model's service.</param>
    public static IServiceCollection AddFontiAgent(this IServiceCollection services, Func<IServiceProvider, HttpMessageHandler> transport)
    {
        services.AddSingleton<ILanguageModel>(provider => new ClaudeModel(
            provider.GetRequiredService<ISettingsStore>(),
            provider.GetRequiredService<ISecretResolver>(),
            new HttpClient(transport(provider)) { Timeout = Timeout.InfiniteTimeSpan },
            provider.GetRequiredService<ILogger<ClaudeModel>>()));
        services.AddSingleton<ITermsReader, TermsReader>();
        services.AddSingleton<IDiscoveryAgent, DiscoveryAgent>();
        services.AddSingleton<IAdapterWriter, AdapterWriter>();
        services.AddSingleton<IEventSorter, EventSorter>();
        return services;
    }
}
