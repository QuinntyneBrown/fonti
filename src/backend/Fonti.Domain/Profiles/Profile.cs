namespace Fonti.Domain.Profiles;

/// <summary>What a topic covers, where, for whom, and how Fonti searches for it (L2-038).</summary>
public sealed record Profile
{
    /// <summary>Also the slug of the topic that the profile's sources belong to.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required Area Area { get; init; }

    public required string Audience { get; init; }

    public required IReadOnlyList<string> LifeStages { get; init; }

    /// <summary>In order: an event takes the first category it fits.</summary>
    public required IReadOnlyList<Category> Categories { get; init; }

    public required IReadOnlyList<SeedQuery> SeedQueries { get; init; }

    public required IReadOnlyList<string> ExcludedPhrases { get; init; }

    /// <summary>The IANA time zone of event times that have no offset.</summary>
    public required string TimeZone { get; init; }

    /// <summary>The oldest age, in years, at which an event's stated ages may start. Older is out of scope (L2-040).</summary>
    public int? OldestAge { get; init; }

    /// <summary>Whether sources that pass every rule are approved without the owner.</summary>
    public required bool AutoApprove { get; init; }

    public required CampaignDefaults Campaign { get; init; }

    /// <summary>Every search the profile calls for: each municipality in order, and in it each category in order.</summary>
    public IReadOnlyList<PlannedSearch> PlanSearches() =>
    [
        .. from municipality in Area.Municipalities
           from category in Categories
           from seed in SeedQueries
           where seed.Category == category.Id
           select new PlannedSearch(municipality, category, seed.Organisation, seed.For(municipality)),
    ];
}

/// <summary>Where a profile's events take place.</summary>
/// <param name="Name">Such as "Greater Toronto Area".</param>
/// <param name="Municipalities">In the order they are searched.</param>
public sealed record Area(string Name, IReadOnlyList<string> Municipalities);

/// <summary>A named group of events within a profile.</summary>
public sealed record Category(string Id, string Name, string Description, IReadOnlyList<string> Examples);

/// <summary>A search that finds one kind of organisation, repeated for each municipality.</summary>
/// <param name="Query">Holds {municipality} where the name goes.</param>
/// <param name="Category">The ID of the category it looks for.</param>
/// <param name="Organisation">The kind of organisation it looks for.</param>
public sealed record SeedQuery(string Query, string Category, string Organisation)
{
    public string For(string municipality) => Query.Replace("{municipality}", municipality, StringComparison.Ordinal);
}

/// <summary>One search of a campaign's plan.</summary>
public sealed record PlannedSearch(string Municipality, Category Category, string Organisation, string Query);

/// <summary>How a campaign for the profile runs, unless the owner says otherwise.</summary>
public sealed record CampaignDefaults(int DurationHours, int MaxRequestsPerDay, long MaxTokensPerDay, int SourceIntervalHours);
