using Fonti.Infrastructure.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fonti.Testing;

/// <summary>
/// A catalog held in memory by EF Core's own fake provider, with no database engine. Every context
/// it creates sees the same data, so one instance stands for one fonti.db across several runs.
/// It runs LINQ only. Put a store that needs SQL behind a port, and fake the port.
/// </summary>
public sealed class FakeCatalog : IDbContextFactory<CatalogContext>
{
    private readonly DbContextOptions<CatalogContext> options =
        new DbContextOptionsBuilder<CatalogContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    public FakeCatalogDatabase Database { get; } = new("20260101000000_Create");

    public CatalogContext CreateDbContext() => new(options);

    /// <summary>Replaces the catalog that AddFontiInfrastructure registered.</summary>
    public void Replace(IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton(options));
        services.Replace(ServiceDescriptor.Scoped<ICatalogDatabase>(_ => Database));
    }
}
