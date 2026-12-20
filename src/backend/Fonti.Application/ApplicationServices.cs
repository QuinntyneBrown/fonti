using Fonti.Application.Adapters;
using Fonti.Application.Discovery;
using Fonti.Application.Campaigns;
using Fonti.Application.Events;
using Fonti.Application.Imports;
using Fonti.Application.Profiles;
using Fonti.Application.Runs;
using Fonti.Application.Settings;
using Fonti.Application.Sources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fonti.Application;

public static class ApplicationServices
{
    /// <summary>Registers the commands and queries, which the CLI, the API and the worker share.</summary>
    public static IServiceCollection AddFontiApplication(this IServiceCollection services)
    {
        services.TryAddScoped<RecordFixtureHandler>();
        services.TryAddScoped<TestAdapterHandler>();
        services.TryAddScoped<MapSourceHandler>();
        services.TryAddScoped<GenerateAdapterHandler>();
        services.TryAddScoped<RunJobHandler>();
        services.TryAddScoped<RunBatchHandler>();
        services.TryAddScoped<Dashboard.DashboardHandler>();
        services.TryAddScoped<Sources.SourceViews>();
        services.TryAddScoped<SourceCatalog>();
        services.TryAddSingleton<RunFactsCache>();
        services.TryAddSingleton<Sources.SourceSnapshot>();
        services.TryAddScoped<SourceBulk>();
        services.TryAddScoped<SourceOrganiser>();
        services.TryAddScoped<Tags.RecordTags>();
        services.TryAddScoped<Tags.TagCatalog>();
        services.TryAddScoped<Tags.TagRemoval>();
        services.TryAddScoped<Tags.TagSearch>();
        services.TryAddScoped<Dashboard.ChangeMarks>();
        services.TryAddSingleton<IJobRunner, ScopedJobRunner>();
        services.TryAddSingleton<JobQueue>();
        services.TryAddSingleton<Agents.AgentQueue>();
        services.TryAddSingleton<Agents.IAgentQueue>(p => p.GetRequiredService<Agents.AgentQueue>());
        services.TryAddSingleton<Agents.AgentHeartbeats>();
        services.TryAddScoped<Agents.AgentStatusQuery>();
        services.TryAddTransient<Agents.AgentLoop>();
        services.TryAddSingleton<ICampaignRunner, CampaignRunner>();
        services.TryAddScoped<CampaignViews>();
        services.TryAddScoped<ProfileViews>();
        services.TryAddScoped<SaveSettingsHandler>();
        services.TryAddScoped<Jobs.JobViews>();
        services.TryAddScoped<Jobs.JobActions>();
        services.TryAddScoped<EventSelection>();
        services.TryAddScoped<DiscoverSourcesHandler>();
        services.TryAddScoped<ImportSourcesHandler>();
        services.TryAddScoped<AutoApprover>();
        services.TryAddScoped<ApproveSourceHandler>();
        services.TryAddScoped<RejectSourceHandler>();
        services.TryAddScoped<RetireSourceHandler>();
        services.TryAddScoped<ScheduleSourceHandler>();
        services.TryAddScoped<SetSettingHandler>();
        services.TryAddScoped<ListProfilesHandler>();
        services.TryAddScoped<AddTargetHandler>();
        services.TryAddScoped<StartCampaignHandler>();
        services.TryAddScoped<StopCampaignHandler>();
        services.TryAddScoped<ResumeCampaignHandler>();
        services.TryAddScoped<RunCampaignHandler>();
        services.TryAddScoped<OnboardSourceHandler>();
        services.TryAddScoped<ICampaignStep, DiscoveryStep>();
        services.TryAddScoped<ImportEventsHandler>();
        return services;
    }
}
