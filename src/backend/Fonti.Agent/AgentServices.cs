using Fonti.Agent.Adapters;
using Fonti.Agent.Events;
using Fonti.Application.Events;
using Fonti.Application.Adapters;
using Fonti.Agent.Discovery;
using Fonti.Application.Discovery;
using Fonti.Application.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Agent;

public static class AgentServices
{
    /// <summary>Registers the discovery agent and the language model it asks: the Claude Code agent, through its queue.</summary>
    /// <param name="services">The services to add to.</param>
    public static IServiceCollection AddFontiAgent(this IServiceCollection services)
    {
        // Every question goes to the Claude Code agent through the queue: Fonti reads no model key (L2-096).
        services.AddSingleton<ILanguageModel, ClaudeCode.QueuedAgentModel>();
        services.AddSingleton<ITermsReader, TermsReader>();
        services.AddSingleton<IDiscoveryAgent, DiscoveryAgent>();
        services.AddSingleton<IAdapterWriter, AdapterWriter>();
        services.AddSingleton<IEventSorter, EventSorter>();
        return services;
    }
}
