using Fonti.Application.Campaigns;
using Fonti.Application.Sources;
using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;

namespace Fonti.Application.Profiles;

/// <summary>A profile on the Profiles screen, or a file with problems that stop it (L2-038).</summary>
/// <param name="Name">Null when the file has problems.</param>
/// <param name="Problems">How many problems stop it; 0 when it reads.</param>
/// <param name="Sources">Sources in its topic.</param>
/// <param name="LastCampaign">Its newest campaign, if it has had one.</param>
public sealed record ProfileLine(
    string Id, string File, string? Name, string? Description, int Problems, bool AutoApprove, int Municipalities, int Categories,
    int Sources, int Approved, CampaignLine? LastCampaign);

/// <summary>A profile's page: the profile, or the problems that stop it, each with its JSON path (L2-038).</summary>
public sealed record ProfileDetails(string Id, string File, Profile? Profile, IReadOnlyList<string> Problems, int Sources, int Approved, CampaignLine? LastCampaign);

/// <summary>Reads the Profiles screen and a profile's page, and turns automatic approval on or off (L2-038, L2-048).</summary>
public sealed class ProfileViews(IProfileStore profiles, ISourceStore sources, CampaignViews campaigns)
{
    public async Task<IReadOnlyList<ProfileLine>> ListAsync(CancellationToken cancellationToken)
    {
        var files = await profiles.ReadAllAsync(cancellationToken);
        var topics = await sources.ListTopicsAsync(cancellationToken);
        var lines = (await campaigns.ListAsync(cancellationToken)).Campaigns;
        return [.. files.Select(file =>
        {
            var (total, approved) = Count(topics, file.Id);
            var p = file.Profile;
            return new ProfileLine(
                file.Id, file.File, p?.Name, p?.Description, file.Problems.Count, p?.AutoApprove ?? false,
                p?.Area.Municipalities.Count ?? 0, p?.Categories.Count ?? 0, total, approved,
                lines.FirstOrDefault(c => c.ProfileId == file.Id));
        })];
    }

    /// <exception cref="InvalidInputException">There is no profile with that ID.</exception>
    public async Task<ProfileDetails> FindAsync(string id, CancellationToken cancellationToken)
    {
        var file = await profiles.ReadAsync(id, cancellationToken);
        var (total, approved) = Count(await sources.ListTopicsAsync(cancellationToken), file.Id);
        var last = (await campaigns.ListAsync(cancellationToken)).Campaigns.FirstOrDefault(c => c.ProfileId == file.Id);
        return new ProfileDetails(file.Id, file.File, file.Profile, file.Problems, total, approved, last);
    }

    /// <summary>Turns automatic approval on or off; nothing else in the file changes (L2-048).</summary>
    /// <exception cref="InvalidInputException">There is no profile with that ID.</exception>
    /// <exception cref="InvalidProfileException">The file has problems.</exception>
    public async Task<ProfileDetails> SetAutoApproveAsync(string id, bool isOn, CancellationToken cancellationToken)
    {
        await profiles.SetAutoApproveAsync(id, isOn, cancellationToken);
        return await FindAsync(id, cancellationToken);
    }

    private static (int Total, int Approved) Count(IReadOnlyList<TopicSummary> topics, string id) =>
        topics.FirstOrDefault(t => t.Topic.Slug == id) is { } topic
            ? (topic.Total, topic.Sources.GetValueOrDefault(SourceState.Approved))
            : (0, 0);
}
