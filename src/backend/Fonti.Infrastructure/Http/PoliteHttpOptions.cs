namespace Fonti.Infrastructure.Http;

/// <summary>Limits that are the same for every request (L2-029, L2-033).</summary>
public sealed record PoliteHttpOptions
{
    /// <summary>How long to wait for a response, and between two pieces of its body.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    public int MaxRedirects { get; init; } = 5;

    public TimeSpan MaxRetryAfter { get; init; } = TimeSpan.FromMinutes(10);

    public IReadOnlyList<TimeSpan> RetryWaits { get; init; } = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8)];
}
