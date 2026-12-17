using System.Globalization;
using Fonti.Domain.Secrets;

namespace Fonti.Domain.Sources;

/// <summary>A place on the web that publishes data, kept in the catalog.</summary>
public sealed class Source(string name, Uri entryUrl, SourceType type)
{
    private const string Prefix = "src_";

    private readonly List<Topic> topics = [];
    private readonly List<SampleItem> sample = [];

    /// <summary>Counted up by the catalog, so that two sources found at the same time never share an ID.</summary>
    public int Number { get; private set; }

    public string Id => $"{Prefix}{Number:0000}";

    public string Name { get; private set; } = name;

    public Uri EntryUrl { get; private set; } = entryUrl;

    /// <summary>The form of the address that finds duplicates (L2-007).</summary>
    public string CanonicalUrl { get; private set; } = UrlNormalizer.Canonicalize(entryUrl);

    public SourceType Type { get; private set; } = type;

    public SourceState State { get; private set; } = SourceState.Proposed;

    /// <summary>Why it was rejected, if it was.</summary>
    public string? RejectedReason { get; private set; }

    public string? Description { get; init; }

    /// <summary>Why the agent included it.</summary>
    public string? Reason { get; init; }

    public SourceAccess Access { get; init; }

    public Uri? TermsUrl { get; init; }

    /// <summary>What robots.txt says about the entry address, in words.</summary>
    public string? RobotsVerdict { get; init; }

    /// <summary>The limit that the source's documentation gives, in its words.</summary>
    public string? RateLimit { get; init; }

    /// <summary>The page that links to this feed, if that is how it was found (L2-007).</summary>
    public Uri? Origin { get; init; }

    /// <summary>Up to 5 items from one live request.</summary>
    public IReadOnlyList<SampleItem> Sample
    {
        get => sample;
        init => sample = [.. value];
    }

    public DateTimeOffset? SampledAt { get; init; }

    /// <summary>Why there is no sample, when that is not a fault of the source (L2-003).</summary>
    public string? SampleNote => Access == SourceAccess.ApiKey && SampledAt is null ? "Needs an API key to sample" : null;

    /// <summary>A source can belong to several topics (L2-006).</summary>
    public IReadOnlyList<Topic> Topics => topics;

    /// <summary>The environment variable that holds this source's API key, if it needs one.</summary>
    public SecretRef? ApiKey { get; private set; }

    /// <summary>The number in an ID such as src_0001, or null if it is not one.</summary>
    public static int? NumberIn(string id) =>
        id.StartsWith(Prefix, StringComparison.Ordinal)
        && int.TryParse(id.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && id == $"{Prefix}{number:0000}"
            ? number
            : null;

    /// <summary>Returns false if the source is already in the topic.</summary>
    public bool AddTo(Topic topic)
    {
        if (topics.Any(t => t.Slug == topic.Slug))
        {
            return false;
        }

        topics.Add(topic);
        return true;
    }

    public void Reject(string reason)
    {
        State = SourceState.Rejected;
        RejectedReason = reason;
    }

    public void UseApiKey(SecretRef? apiKey) => ApiKey = apiKey;
}
