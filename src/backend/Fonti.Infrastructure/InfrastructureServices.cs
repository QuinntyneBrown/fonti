using Fonti.Infrastructure.Output;
using Fonti.Application.Adapters;
using Fonti.Application.Campaigns;
using Fonti.Application.Fetching;
using Fonti.Application.Imports;
using Fonti.Application.Profiles;
using Fonti.Application.Runs;
using Fonti.Application.Secrets;
using Fonti.Application.Settings;
using Fonti.Application.Sources;
using Fonti.Application.Tags;
using Fonti.Infrastructure.Adapters;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Imports;
using Fonti.Infrastructure.Logging;
using Fonti.Infrastructure.Profiles;
using Fonti.Infrastructure.Secrets;
using Fonti.Infrastructure.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fonti.Infrastructure;

public static class InfrastructureServices
{
    /// <summary>Registers everything that reaches the disk, the network or the environment.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="verbose">Where each HTTP request is also printed, with --verbose.</param>
    public static IServiceCollection AddFontiInfrastructure(
        this IServiceCollection services, Func<string, string?> environment, TextWriter? verbose = null)
    {
        services.AddSingleton<SecretMasker>();
        services.AddSingleton<Fonti.Application.Agents.ITuttiClient>(provider => new Agents.TuttiClient(
            provider.GetService<HttpMessageHandler>() ?? new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            }, () => environment("TUTTI_TOKEN")));
        services.AddSingleton(provider => new SecretResolver(environment, provider.GetRequiredService<SecretMasker>()));
        services.AddSingleton<ISecretResolver>(provider => provider.GetRequiredService<SecretResolver>());
        services.AddSingleton<KnownSecrets>();
        services.AddSingleton<FixtureScrubber>();
        services.AddSingleton<ILoggerFactory>(provider => new Serilog.Extensions.Logging.SerilogLoggerFactory(
            FontiLog.Create(provider.GetRequiredService<DataFolder>(), provider.GetRequiredService<SecretMasker>(), verbose), dispose: true));
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton<IRunStore, CatalogRunStore>();
        services.AddSingleton<Fonti.Application.Agents.IAgentJobStore, CatalogAgentJobStore>();
        services.AddSingleton<Fonti.Application.Agents.IAgentHeartbeatStore, Agents.FileAgentHeartbeatStore>();
        services.AddSingleton<Fonti.Application.Agents.IAgentCliRunner>(provider => new Agents.ProcessClaudeRunner(environment, provider.GetRequiredService<DataFolder>()));
        services.AddSingleton<IRunLog, Logging.RunLogFiles>();
        services.AddSingleton<RunRecorder>();
        services.AddSingleton<ISourceStore, CatalogSourceStore>();
        services.AddSingleton<ICollectionStore, CatalogCollectionStore>();
        services.AddSingleton<IViewStore, CatalogViewStore>();
        services.AddSingleton<ITagStore, CatalogTagStore>();
        services.AddSingleton<ITagRemover, CatalogTagRemover>();
        services.AddSingleton<IRecordFinder, CatalogRecordFinder>();
        services.AddSingleton<ICampaignStore, CatalogCampaignStore>();
        services.AddSingleton<IFixtureStore, FixtureFiles>();
        services.AddSingleton<IEventFiles, EventFiles>();
        services.AddSingleton<ProfileFiles>();
        services.AddSingleton<IProfileStore>(provider => provider.GetRequiredService<ProfileFiles>());
        services.AddSingleton(DataFolder.Resolve(environment));
        services.AddSingleton<ISettingsStore, SettingsFile>();
        services.AddSingleton<IEventFileReader, EventFileReader>();
        services.AddSingleton<IImportTargets, DatabaseTargets>();
        services.AddDbContextFactory<CatalogContext>((provider, options) => options.UseSqlite(
            new SqliteConnectionStringBuilder { DataSource = provider.GetRequiredService<DataFolder>().Catalog }.ToString()));
        services.AddScoped<ICatalogDatabase, SqliteCatalogDatabase>();
        services.AddSingleton<Fonti.Application.Sources.ICatalogStamp, SqliteCatalogStamp>();
        services.AddScoped<ICatalogUpgrade, SourceTagUpgrade>();
        services.AddScoped<CatalogMigrator>();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPause, Pause>();
        services.AddSingleton<IHostResolver, DnsHostResolver>();
        services.AddSingleton<AddressGuard>();
        services.AddSingleton<HostGate>();
        services.AddSingleton<PoliteHttpOptions>();
        services.AddSingleton<IRobotsStore, CatalogRobotsStore>();
        services.AddSingleton(provider => new HttpTransport(new IdentityHandler(provider.GetRequiredService<ISettingsStore>())
        {
            InnerHandler = Logged(provider, HttpTransport.CreateHandler(provider.GetRequiredService<AddressGuard>())),
        }));
        services.AddSingleton<IPoliteHttpClient, PoliteHttpClient>();
        return services;
    }

    private static RequestLogHandler Logged(IServiceProvider provider, HttpMessageHandler inner) =>
        new(provider.GetRequiredService<ILogger<RequestLogHandler>>(), provider.GetRequiredService<TimeProvider>()) { InnerHandler = inner };
}
