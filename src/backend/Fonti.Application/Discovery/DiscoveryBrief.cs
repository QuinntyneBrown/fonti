using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;

namespace Fonti.Application.Discovery;

/// <summary>What one discovery looks for.</summary>
/// <param name="Topic">The topic that the sources found belong to.</param>
/// <param name="Searches">In the order they are made.</param>
/// <param name="Profile">The profile that guides the search, if there is one.</param>
public sealed record DiscoveryBrief(Topic Topic, IReadOnlyList<DiscoverySearch> Searches, Profile? Profile)
{
    public static DiscoveryBrief For(Topic topic) => new(topic, [new DiscoverySearch(topic.Name, null)], null);

    public static DiscoveryBrief For(Profile profile) => new(
        new Topic(profile.Id, profile.Name),
        [.. profile.PlanSearches().Select(s => new DiscoverySearch(s.Query, $"{s.Category.Name} from this kind of organisation: {s.Organisation}"))],
        profile);
}

/// <param name="Query">What to search the web for.</param>
/// <param name="LookingFor">What the search should find, if the query is part of a plan.</param>
public sealed record DiscoverySearch(string Query, string? LookingFor);
