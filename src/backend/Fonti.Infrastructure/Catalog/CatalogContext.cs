using Fonti.Domain.Campaigns;
using Fonti.Domain;
using Fonti.Domain.Runs;
using Fonti.Domain.Secrets;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Fonti.Infrastructure.Http;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Fonti.Infrastructure.Catalog;

/// <summary>The catalog: one SQLite file in the data folder.</summary>
public sealed class CatalogContext(DbContextOptions<CatalogContext> options) : DbContext(options)
{
    /// <summary>
    /// The JSON list of tag names each source kept before shared tags, in the Tags column of Sources.
    /// Only <see cref="SourceTagUpgrade"/> reads it, and it leaves it empty (L2-077).
    /// </summary>
    internal const string LegacyTags = "LegacyTags";

    public DbSet<Source> Sources => Set<Source>();

    public DbSet<Topic> Topics => Set<Topic>();

    public DbSet<Run> Runs => Set<Run>();

    /// <summary>The model's questions, waiting for the installed agent or answered by it (L2-090).</summary>
    public DbSet<Fonti.Domain.Agents.AgentJob> AgentJobs => Set<Fonti.Domain.Agents.AgentJob>();

    /// <summary>What each source's last successful run left for its next, which only a job reads.</summary>
    public DbSet<SourceMemoryRow> SourceMemories => Set<SourceMemoryRow>();

    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<RobotsFile> RobotsFiles => Set<RobotsFile>();

    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<SavedView> SavedViews => Set<SavedView>();

    public DbSet<Tag> Tags => Set<Tag>();

    /// <summary>Which sources, job runs and campaigns hold which tags.</summary>
    public DbSet<TagAssignment> TagAssignments => Set<TagAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A search by tag compares a record's number with the number in an assignment's record ID (L2-079).
        var number = new IntTypeMapping("INTEGER", System.Data.DbType.Int32);
        modelBuilder.HasDbFunction(typeof(TagConditionSql).GetMethod(nameof(TagConditionSql.NumberIn))!)
            .HasTranslation(arguments => new SqlUnaryExpression(
                System.Linq.Expressions.ExpressionType.Convert,
                new SqlFunctionExpression(
                    "substr", [arguments[0], new SqlConstantExpression(TagConditionSql.Prefix + 1, number)], nullable: true, argumentsPropagateNullability: [true, true],
                    typeof(string), new StringTypeMapping("TEXT", System.Data.DbType.String)),
                typeof(int),
                number));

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
            source.Property(s => s.EveryMinutes);
            source.Ignore(s => s.Every);
            source.Ignore(s => s.NextRunAt);
            source.Ignore(s => s.NeedsAttention);
            source.Property(s => s.Attention);
            source.Property(s => s.FailuresInARow);
            source.Property(s => s.RunsWithItemsInARow);
            source.HasIndex(s => s.CanonicalUrl).IsUnique();
            source.Property(s => s.Name);
            source.Property(s => s.EntryUrl);
            source.Property(s => s.State).HasConversion<string>().IsConcurrencyToken();
            source.Property(s => s.Terms).HasConversion(terms => terms!.Value.KebabName(), name => EnumNames.Parse<TermsVerdict>(name));
            source.Property(s => s.ApprovedBy).HasConversion(by => by!.Value.KebabName(), name => EnumNames.Parse<ApprovedBy>(name));
            source.PrimitiveCollection(s => s.ApprovalRules).HasDefaultValueSql("'[]'");
            source.PrimitiveCollection(s => s.Categories).HasDefaultValueSql("'[]'");
            source.Property(s => s.Type).HasConversion(type => type.KebabName(), name => EnumNames.Parse<SourceType>(name));
            source.Property(s => s.Access).HasConversion(access => access.KebabName(), name => EnumNames.Parse<SourceAccess>(name));
            foreach (var time in new[] { nameof(Source.SampledAt), nameof(Source.ApprovedAt), nameof(Source.RejectedAt), nameof(Source.RetiredAt), nameof(Source.AdapterTestedAt), nameof(Source.LastRunAt), nameof(Source.LastSucceededAt), nameof(Source.AttentionSince), nameof(Source.FoundAt), nameof(Source.RecoveredAt), nameof(Source.NoteChangedAt), nameof(Source.SnoozedUntil) })
            {
                source.Property<DateTimeOffset?>(time).HasConversion(t => t!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            }

            source.OwnsMany(s => s.Sample, sample => sample.ToJson());
            source.Ignore(s => s.Marks);
            source.Property(s => s.Favourite);
            source.Property(s => s.Rating);
            source.Property(s => s.Note);
            source.Property(s => s.ScoreSetTo);
            source.Property(s => s.ScoreReason);
            source.Property(s => s.Troubleshooting);
            source.Property(s => s.Visibility).HasConversion(visibility => visibility.KebabName(), name => EnumNames.Parse<Visibility>(name)).HasDefaultValueSql("'unknown'");
            source.Ignore(s => s.Tags);
            source.Property<string>(LegacyTags).HasColumnName("Tags").IsRequired().HasDefaultValueSql("'[]'").HasValueGenerator<NoLegacyTags>();
            source.Ignore(s => s.TroubleshootingLog);
            source.Property<List<TroubleshootingEntry>>("troubleshootingLog").HasColumnName("TroubleshootingLog").HasDefaultValueSql("'[]'")
                .HasConversion(
                    log => JsonSerializer.Serialize(log, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<TroubleshootingEntry>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<List<TroubleshootingEntry>>((a, b) => a!.SequenceEqual(b!), log => log.Count, log => log.ToList()));
            source.Property(s => s.ApiKey)
                .HasColumnName("ApiKeyEnv")
                .HasConversion(key => key!.Name, name => new SecretRef(name));
            source.HasMany(s => s.Topics).WithMany().UsingEntity("SourceTopics");
        });

        modelBuilder.Entity<SourceMemoryRow>(memory =>
        {
            memory.ToTable("SourceMemories");
            memory.HasKey(m => m.SourceNumber);
            memory.HasOne<Source>().WithOne().HasForeignKey<SourceMemoryRow>(m => m.SourceNumber).OnDelete(DeleteBehavior.Cascade);
            memory.Property(m => m.Cursor);
            memory.Property(m => m.Versions);
            memory.Property(m => m.Fingerprints);
        });

        modelBuilder.Entity<Topic>(topic =>
        {
            topic.HasKey(t => t.Slug);
            topic.Property(t => t.Name);
        });

        modelBuilder.Entity<Fonti.Domain.Agents.AgentJob>(job =>
        {
            job.HasKey(j => j.Number);
            job.Property(j => j.Number).ValueGeneratedOnAdd();
            job.Ignore(j => j.Id);
            job.Ignore(j => j.IsActive);
            job.Property(j => j.Kind).HasConversion<string>();
            job.Property(j => j.Status).HasConversion<string>();
            job.Property(j => j.Instructions);
            job.Property(j => j.Data);
            job.Property(j => j.Schema);
            job.Property(j => j.Tools);
            job.Property(j => j.Hash);
            job.Property(j => j.Attempts);
            job.Property(j => j.QueuedAt).HasConversion(time => time.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            job.Property(j => j.StartedAt).HasConversion(time => time!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            job.Property(j => j.EndedAt).HasConversion(time => time!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
            job.Property(j => j.Result);
            job.Property(j => j.Reason);
            job.Property(j => j.Tokens);
            job.Property(j => j.Delivery).HasConversion(
                value => System.Text.Json.JsonSerializer.Serialize(value, (System.Text.Json.JsonSerializerOptions?)null),
                json => System.Text.Json.JsonSerializer.Deserialize<Fonti.Domain.Agents.TuttiDelivery>(json, (System.Text.Json.JsonSerializerOptions?)null));
            job.HasIndex(j => new { j.Status, j.Number });
            job.HasIndex(j => j.Hash);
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

        modelBuilder.Entity<Collection>(collection =>
        {
            collection.HasKey(c => c.Number);
            collection.Property(c => c.Number).ValueGeneratedOnAdd();
            collection.Ignore(c => c.Id);
            collection.Property(c => c.Name);
            collection.HasIndex(c => c.Name).IsUnique();
            collection.Property(c => c.Position);
            collection.Ignore(c => c.SourceIds);
            collection.Property<List<string>>("sourceIds").HasColumnName("SourceIds").HasDefaultValueSql("'[]'")
                .HasConversion(
                    ids => JsonSerializer.Serialize(ids, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<List<string>>((a, b) => a!.SequenceEqual(b!), ids => ids.Aggregate(0, HashCode.Combine), ids => ids.ToList()));
        });

        modelBuilder.Entity<SavedView>(view =>
        {
            view.HasKey(v => v.Number);
            view.Property(v => v.Number).ValueGeneratedOnAdd();
            view.Ignore(v => v.Id);
            view.Property(v => v.Name);
            view.HasIndex(v => v.Name).IsUnique();
            view.Property(v => v.Query);
            view.Property(v => v.Position);
        });

        modelBuilder.Entity<Tag>(tag =>
        {
            tag.HasKey(t => t.Number);
            tag.Property(t => t.Number).ValueGeneratedOnAdd();
            tag.Ignore(t => t.Id);
            tag.Property(t => t.Name);
            tag.Property(t => t.LookupName);
            tag.HasIndex(t => t.LookupName).IsUnique();
            tag.Property(t => t.Colour).HasConversion(colour => colour.KebabName(), name => EnumNames.Parse<TagColour>(name));
            tag.Property(t => t.Description);
            tag.Property(t => t.CreatedBy);
            tag.Property(t => t.CreatedAt).HasConversion(time => time!.Value.ToUnixTimeMilliseconds(), ms => DateTimeOffset.FromUnixTimeMilliseconds(ms));
        });

        modelBuilder.Entity<TagAssignment>(assignment =>
        {
            assignment.ToTable("TagAssignments");
            assignment.HasKey(a => new { a.Kind, a.RecordId, a.TagNumber });
            assignment.Property(a => a.Kind).HasConversion(kind => kind.KebabName(), name => EnumNames.Parse<RecordKind>(name));
            assignment.Property(a => a.Position);
            assignment.HasOne(a => a.Tag).WithMany().HasForeignKey(a => a.TagNumber).OnDelete(DeleteBehavior.Cascade);
            assignment.HasIndex(a => a.TagNumber);
        });

        modelBuilder.Entity<RobotsFile>(file =>
        {
            file.HasKey(f => f.Origin);
            file.Property(f => f.FetchedAt).HasConversion(time => time.ToUnixTimeSeconds(), seconds => DateTimeOffset.FromUnixTimeSeconds(seconds));
        });
    }
}

/// <summary>A new source has no legacy tags, on any database.</summary>
internal sealed class NoLegacyTags : ValueGenerator<string>
{
    public override bool GeneratesTemporaryValues => false;

    public override string Next(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry) => "[]";
}

/// <summary>Lets `dotnet ef migrations add` build the context without the application.</summary>
internal sealed class CatalogContextFactory : IDesignTimeDbContextFactory<CatalogContext>
{
    public CatalogContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CatalogContext>().UseSqlite("Data Source=:memory:").Options);
}
