using Fonti.Application.Settings;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Infrastructure;

public static class InfrastructureServices
{
    /// <summary>Registers the data folder, the catalog and the settings file.</summary>
    public static IServiceCollection AddFontiInfrastructure(this IServiceCollection services, Func<string, string?> environment)
    {
        services.AddSingleton(DataFolder.Resolve(environment));
        services.AddSingleton<ISettingsStore, SettingsFile>();
        services.AddDbContext<CatalogContext>((provider, options) => options.UseSqlite(
            new SqliteConnectionStringBuilder { DataSource = provider.GetRequiredService<DataFolder>().Catalog }.ToString()));
        services.AddScoped(provider => new CatalogMigrator(provider.GetRequiredService<CatalogContext>()));
        return services;
    }
}
