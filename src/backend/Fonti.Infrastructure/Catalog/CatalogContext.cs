using Fonti.Domain.Campaigns;
using Fonti.Domain;
using Fonti.Domain.Runs;
using Fonti.Domain.Secrets;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Http;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Design;

namespace Fonti.Infrastructure.Catalog;

/// <summary>The catalog: one SQLite file in the data folder.</summary>
public sealed class CatalogContext(DbContextOptions<CatalogContext> options) : DbContext(options)
{
    public DbSet<Source> Sources => Set<Source>();

    public DbSet<Topic> Topics => Set<Topic>();

    public DbSet<Run> Runs => Set<Run>();

    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<RobotsFile> RobotsFiles => Set<RobotsFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Source>(source =>
        {
            source.HasKey(s => s.Number);
            source.Property(s => s.Number).ValueGeneratedOnAdd();
            source.Ignore(s => s.Id);
            source.Ignore(s => s.SampleNote);
            source.Ignore(s => s.MaxBytes);
            source.Ignore(s => s.Mapping);
            source.Property<SortedDictionary<string, string>>("mapping")
                .HasColumnName("Mapping")
                .HasDefaultValueSql("'{}'")
                .HasConversion(
                    fields => JsonSerializer.Serialize(fields, (JsonSerializerOptions?)null),
                    json => new SortedDictionary<string, string>(JsonSerializer.Deserialize<Dictionary<string, string>>(json, (JsonSerializerOptions?)null)!, StringComparer.Ordinal),
                    new ValueComparer<SortedDictionary<string, string>>(
                        (a, b) => a!.SequenceEqual(b!),
                        fields => fields.Aggregate(0, (hash, field) => HashCode.Combine(hash, field.Key, field.Value)),
                        fields => new SortedDictionary<string, string>(fields, StringComparer.Ordinal)));
            source.Property(s => s.Cursor);
            source.Property(s => s.EveryMinutes);
            source.Ignore(s => s.Every);
            source.Ignore(s => s.NextRunAt);
            source.Ignore(s => s.NeedsAttention);
            source.Property(s => s.Attention);
            source.Property(s => s.FailuresInARow);
            source.Property(s => s.RunsWithItemsInARow);
            source.Property(s => s.Versions)
                .HasDefaultValueSql("'{}'")
                .HasConversion(
                    versions => JsonSerializer.Serialize(versions, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<Dictionary<string, PageVersion>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyDictionary<string, PageVersion>>(
                        (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
                        versions => versions.Aggregate(0, (hash, version) => HashCode.Combine(hash, version.Key, version.Value)),
                        versions => new Dictionary<string, PageVersion>(versions)));
            source.Property(s => s.Fingerprints)
                .HasDefaultValueSql("'{}'")
                .HasConversion(
                    prints => JsonSerializer.Serialize(prints, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<Dictionary<string, string>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyDictionary<string, string>>(
                        (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
                        prints => prints.Aggregate(0, (hash, print) => HashCode.Combine(hash, print.Key, print.Value)),
                        prints => new Dictionary<string, string>(prints)));
            source.HasIndex(s => s.CanonicalUrl).IsUnique();
            source.Property(s => s.Name);
            source.Property(s => s.EntryUrl);
            source.Property(s => s.State).HasConversion<string>().IsConcurrencyToken();
            source.Property(s => s.Terms).HasConversion(terms => terms!.Value.KebabName(), name => EnumNames.Parse<TermsVerdict>(name));
            source.Property(s => s.ApprovedBy).HasConversion(by => by!.Value.KebabName(), name => EnumNames.Parse<ApprovedBy>(name));
            source.PrimitiveCollection(s => s.ApprovalRules).HasDefaultValueSql("'[]'");
            source.Property(s => s.Type).HasConversion(type => type.KebabName(), name => EnumNames.Parse<SourceType>(name));
            source.Property(s => s.Access).HasConversion(access => access.KebabName(), name => EnumNames.Parse<SourceAccess>(name));
            foreach (var time in new[] { nameof(Source.SampledAt), nameof(Source.ApprovedAt), nameof(Source.RejectedAt), nameof(Source.RetiredAt), nameof(Source.AdapterTestedAt), nameof(Source.LastRunAt), nameof(Source.LastSucceededAt), nameof(Source.AttentionSince) })
            {
                source.Property<DateTimeOffset?>(time).HasConversion(t => t!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            }

            source.OwnsMany(s => s.Sample, sample => sample.ToJson());
            source.Property(s => s.ApiKey)
                .HasColumnName("ApiKeyEnv")
                .HasConversion(key => key!.Name, name => new SecretRef(name));
            source.HasMany(s => s.Topics).WithMany().UsingEntity("SourceTopics");
        });

        modelBuilder.Entity<Topic>(topic =>
        {
            topic.HasKey(t => t.Slug);
            topic.Property(t => t.Name);
        });

        modelBuilder.Entity<Run>(run =>
        {
            run.HasKey(r => r.Number);
            run.Property(r => r.Number).ValueGeneratedOnAdd();
            run.Ignore(r => r.Id);
            run.Ignore(r => r.NeedsSetup);
            run.Property(r => r.Kind).HasConversion<string>();
            run.Property(r => r.SourceId);
            run.Property(r => r.Topic);
            run.Property(r => r.StartedAt).HasConversion(time => time.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            run.Property(r => r.EndedAt).HasConversion(time => time!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            run.Property(r => r.Result).HasConversion<string>();
            run.Property(r => r.LeftOut)
                .HasDefaultValueSql("'{}'")
                .HasConversion(
                    counts => JsonSerializer.Serialize(counts, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<Dictionary<string, int>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyDictionary<string, int>>(
                        (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
                        counts => counts.Aggregate(0, (hash, count) => HashCode.Combine(hash, count.Key, count.Value)),
                        counts => new Dictionary<string, int>(counts)));
            run.Property(r => r.Notes)
                .HasDefaultValueSql("'[]'")
                .HasConversion(
                    notes => JsonSerializer.Serialize(notes, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyList<string>>((a, b) => a!.SequenceEqual(b!), notes => notes.Aggregate(0, HashCode.Combine), notes => notes.ToList()));
            run.HasIndex(r => r.StartedAt);
            run.HasIndex(r => new { r.SourceId, r.StartedAt });
        });

        modelBuilder.Entity<Campaign>(campaign =>
        {
            campaign.HasKey(c => c.Number);
            campaign.Property(c => c.Number).ValueGeneratedOnAdd();
            campaign.Ignore(c => c.Id);
            campaign.Ignore(c => c.Duration);
            campaign.Ignore(c => c.TimeLeft);
            campaign.Ignore(c => c.NextStep);
            campaign.Property(c => c.ProfileId);
            campaign.Property(c => c.State).HasConversion<string>().IsConcurrencyToken();
            campaign.Property(c => c.Plan)
                .HasConversion(
                    plan => JsonSerializer.Serialize(plan, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<CampaignStep>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyList<CampaignStep>>((a, b) => a!.SequenceEqual(b!), plan => plan.Count, plan => plan.ToList()));
            campaign.Property(c => c.Coverage)
                .HasDefaultValue(Array.Empty<CoverageCount>())
                .HasConversion(
                    coverage => JsonSerializer.Serialize(coverage, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<CoverageCount>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyList<CoverageCount>>((a, b) => a!.SequenceEqual(b!), coverage => coverage.Count, coverage => coverage.ToList()));
            foreach (var time in new[] { nameof(Campaign.StartedAt), nameof(Campaign.CheckedInAt) })
            {
                campaign.Property<DateTimeOffset>(time).HasConversion(t => t.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            }

            campaign.Property(c => c.BudgetDay);
            campaign.Property(c => c.WaitingUntil).HasConversion(t => t!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            campaign.Property(c => c.EndedAt).HasConversion(t => t!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            foreach (var count in new[]
            {
                nameof(Campaign.DurationMinutes), nameof(Campaign.RunningSeconds), nameof(Campaign.StepsDone), nameof(Campaign.StepsFailed),
                nameof(Campaign.CandidatesFound), nameof(Campaign.ApprovedByRule), nameof(Campaign.AwaitingReview),
                nameof(Campaign.WorkingAdapters), nameof(Campaign.JobsRun), nameof(Campaign.EventsWritten), nameof(Campaign.SourcesFailed),
                nameof(Campaign.MaxRequestsPerDay), nameof(Campaign.MaxTokensPerDay), nameof(Campaign.RequestsToday), nameof(Campaign.TokensToday),
            })
            {
                campaign.Property(count);
            }

            campaign.Property(c => c.StepsDone).IsConcurrencyToken();
            campaign.Property(c => c.StopRequested);
            campaign.Property(c => c.Ended);
            campaign.HasIndex(c => c.ProfileId);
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
