using Fonti.Infrastructure.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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
    private readonly DbContextOptions<CatalogContext> options;

    public FakeCatalog()
        : this(new DbContextOptionsBuilder<CatalogContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options)
    {
    }

    private FakeCatalog(DbContextOptions<CatalogContext> options) => this.options = options;

    public FakeCatalogDatabase Database { get; } = new("20260101000000_Create");

    public CatalogContext CreateDbContext() => new(options);

    /// <summary>The same data, seen through an interceptor. The fake enforces no unique index, so a test can refuse a save with one.</summary>
    public FakeCatalog With(IInterceptor interceptor) =>
        new(new DbContextOptionsBuilder<CatalogContext>(options).AddInterceptors(interceptor).Options);

    /// <summary>Replaces the catalog that AddFontiInfrastructure registered.</summary>
    public void Replace(IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton(options));
        services.Replace(ServiceDescriptor.Scoped<ICatalogDatabase>(_ => Database));
        services.Replace(ServiceDescriptor.Singleton<Fonti.Application.Sources.ICatalogStamp>(new EveryReadChanges()));
    }

    /// <summary>The in-memory catalog has no data_version, so every read sees a change and nothing is kept stale.</summary>
    private sealed class EveryReadChanges : Fonti.Application.Sources.ICatalogStamp
    {
        private long reads;

        public Task<long> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Interlocked.Increment(ref reads));
    }
}
