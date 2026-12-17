using Fonti.Domain.Sources;

namespace Fonti.Application.Discovery;

/// <summary>Searches the web and checks what it finds. It changes nothing in the catalog.</summary>
public interface IDiscoveryAgent
{
    /// <summary>Gives each address as soon as it is checked.</summary>
    IAsyncEnumerable<Finding> DiscoverAsync(DiscoveryBrief brief, CancellationToken cancellationToken);
}

/// <summary>An address the agent checked.</summary>
/// <param name="Source">What to save: a candidate, or a source rejected because it needs a sign-in. Null to save nothing.</param>
/// <param name="Rejection">Why it is no candidate, or null if it is one.</param>
public sealed record Finding(Uri Url, Source? Source, string? Rejection)
{
    public static Finding Candidate(Source source) => new(source.EntryUrl, source, null);

    public static Finding Rejected(Uri url, string reason) => new(url, null, reason);

    public static Finding NeedsSignIn(Source source, DateTimeOffset at)
    {
        source.Reject("Needs a sign-in", at);
        return new Finding(source.EntryUrl, source, source.RejectedReason);
    }
}
