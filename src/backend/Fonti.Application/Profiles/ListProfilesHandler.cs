using Fonti.Application.Sources;
using Fonti.Domain.Profiles;

namespace Fonti.Application.Profiles;

public sealed record ProfileSummary(Profile Profile, int Sources);

/// <summary>Lists every profile with its number of sources (L2-038).</summary>
public sealed class ListProfilesHandler(IProfileStore profiles, ISourceStore sources)
{
    public async Task<IReadOnlyList<ProfileSummary>> HandleAsync(CancellationToken cancellationToken)
    {
        var all = await profiles.ListAsync(cancellationToken);
        var topics = await sources.ListTopicsAsync(cancellationToken);
        return [.. all.Select(p => new ProfileSummary(p, topics.FirstOrDefault(t => t.Topic.Slug == p.Id)?.Total ?? 0))];
    }
}
