using Fonti.Domain.Secrets;

namespace Fonti.Domain.Sources;

/// <summary>A place on the web that publishes data, kept in the catalog.</summary>
public sealed class Source
{
    private readonly List<Topic> topics = [];

    public Source(string id, string name, Uri entryUrl)
    {
        Id = id;
        Name = name;
        EntryUrl = entryUrl;
    }

    public string Id { get; }

    public string Name { get; private set; }

    public Uri EntryUrl { get; private set; }

    public SourceState State { get; private set; } = SourceState.Proposed;

    /// <summary>A source can belong to several topics (L2-006).</summary>
    public IReadOnlyList<Topic> Topics => topics;

    /// <summary>The environment variable that holds this source's API key, if it needs one.</summary>
    public SecretRef? ApiKey { get; private set; }

    public void AddTo(Topic topic)
    {
        if (topics.All(t => t.Slug != topic.Slug))
        {
            topics.Add(topic);
        }
    }

    public void UseApiKey(SecretRef? apiKey) => ApiKey = apiKey;
}
