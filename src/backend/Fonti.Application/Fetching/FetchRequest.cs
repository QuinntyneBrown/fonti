namespace Fonti.Application.Fetching;

/// <summary>One address to read, with the limits its source sets.</summary>
public sealed record FetchRequest(Uri Url)
{
    public const long DefaultMaxBytes = 50L * 1024 * 1024;
    public const long LargestMaxBytes = 1024L * 1024 * 1024;

    private static readonly string[] OwnHeaders = ["User-Agent", "Cookie", "Host"];

    /// <summary>The most that is read, after decompression. The owner can raise it for a source up to 1 GB.</summary>
    public long MaxBytes
    {
        get;
        init => field = value is > 0 and <= LargestMaxBytes ? value : throw new ArgumentOutOfRangeException(nameof(MaxBytes));
    } = DefaultMaxBytes;

    /// <summary>The time between requests the source's own documentation asks for, if it does.</summary>
    public TimeSpan Delay { get; init; }

    /// <summary>Extra headers, such as an API key or If-None-Match. They are sent to the first host only.</summary>
    public IReadOnlyDictionary<string, string> Headers
    {
        get;
        init => field = value.Keys.Any(name => OwnHeaders.Contains(name, StringComparer.OrdinalIgnoreCase))
            ? throw new ArgumentException("A request cannot set its own user agent, host or cookies.", nameof(Headers))
            : value;
    } = new Dictionary<string, string>();
}
