using Fonti.Application.Fetching;
using Fonti.Application.Settings;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Infrastructure;

public static class InfrastructureServices
{
    /// <summary>Registers the data folder, the catalog, the settings file and the polite HTTP client.</summary>
    public static IServiceCollection AddFontiInfrastructure(this IServiceCollection services, Func<string, string?> environment)
    {
        services.AddSingleton(DataFolder.Resolve(environment));
        services.AddSingleton<ISettingsStore, SettingsFile>();
        services.AddDbContextFactory<CatalogContext>((provider, options) => options.UseSqlite(
            new SqliteConnectionStringBuilder { DataSource = provider.GetRequiredService<DataFolder>().Catalog }.ToString()));
        services.AddScoped(provider => new CatalogMigrator(provider.GetRequiredService<CatalogContext>()));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPause, Pause>();
        services.AddSingleton<IHostResolver, DnsHostResolver>();
        services.AddSingleton<AddressGuard>();
        services.AddSingleton<HostGate>();
        services.AddSingleton<PoliteHttpOptions>();
        services.AddSingleton<IRobotsStore, CatalogRobotsStore>();
        services.AddSingleton(provider => new HttpTransport(new IdentityHandler(provider.GetRequiredService<ISettingsStore>())
        {
            InnerHandler = HttpTransport.CreateHandler(provider.GetRequiredService<AddressGuard>()),
        }));
        services.AddSingleton<IPoliteHttpClient, PoliteHttpClient>();
        return services;
    }
}
