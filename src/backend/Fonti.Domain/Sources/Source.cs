using Fonti.Domain.Secrets;

namespace Fonti.Domain.Sources;

/// <summary>A place on the web that publishes data, kept in the catalog.</summary>
public sealed class Source
{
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

    /// <summary>The environment variable that holds this source's API key, if it needs one.</summary>
    public SecretRef? ApiKey { get; private set; }

    public void UseApiKey(SecretRef? apiKey) => ApiKey = apiKey;
}
