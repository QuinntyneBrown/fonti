using Fonti.Domain.Secrets;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Fonti.Infrastructure.Catalog;

/// <summary>The catalog: one SQLite file in the data folder.</summary>
public sealed class CatalogContext(DbContextOptions<CatalogContext> options) : DbContext(options)
{
    public DbSet<Source> Sources => Set<Source>();

    public DbSet<RobotsFile> RobotsFiles => Set<RobotsFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Source>(source =>
        {
            source.HasKey(s => s.Id);
            source.Property(s => s.Name);
            source.Property(s => s.EntryUrl);
            source.Property(s => s.State).HasConversion<string>();
            source.Property(s => s.ApiKey)
                .HasColumnName("ApiKeyEnv")
                .HasConversion(key => key!.Name, name => new SecretRef(name));
        });

        modelBuilder.Entity<RobotsFile>(file =>
        {
            file.HasKey(f => f.Origin);
            file.Property(f => f.FetchedAt).HasConversion(time => time.ToUnixTimeSeconds(), seconds => DateTimeOffset.FromUnixTimeSeconds(seconds));
        });
    }
}

/// <summary>Lets `dotnet ef migrations add` build the context without the application.</summary>
internal sealed class CatalogContextFactory : IDesignTimeDbContextFactory<CatalogContext>
{
    public CatalogContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CatalogContext>().UseSqlite("Data Source=:memory:").Options);
}
