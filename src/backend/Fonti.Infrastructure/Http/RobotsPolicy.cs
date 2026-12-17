using System.Collections.Concurrent;
using System.Text;
using Fonti.Application.Fetching;
using Fonti.Domain.Robots;

namespace Fonti.Infrastructure.Http;

/// <summary>
/// The rules each host sets in robots.txt. A file is kept for 24 hours. A host whose file cannot
/// be read is disallowed, and is asked again after 10 minutes (L2-023).
/// </summary>
internal sealed class RobotsPolicy(IRobotsStore store, TimeProvider clock)
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromHours(24);
    private static readonly TimeSpan UnreadableFor = TimeSpan.FromMinutes(10);
    private const int MostRead = 512 * 1024;

    private readonly ConcurrentDictionary<string, DateTimeOffset> unreadable = [];
    private readonly ConcurrentDictionary<string, SemaphoreSlim> reading = [];

    /// <summary>The host's rules, or null when they could not be read.</summary>
    public async Task<RobotsRules?> RulesAsync(Uri url, Func<Uri, Task<FetchResult>> fetch, CancellationToken cancellationToken)
    {
        // Requests that start together share one reading of the file.
        var origin = url.GetLeftPart(UriPartial.Authority);
        var turn = reading.GetOrAdd(origin, _ => new SemaphoreSlim(1, 1));
        await turn.WaitAsync(cancellationToken);
        try
        {
            return await RulesAsync(origin, url, fetch, cancellationToken);
        }
        finally
        {
            turn.Release();
        }
    }

    private async Task<RobotsRules?> RulesAsync(string origin, Uri url, Func<Uri, Task<FetchResult>> fetch, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (unreadable.TryGetValue(origin, out var since) && now - since < UnreadableFor)
        {
            return null;
        }

        var file = await store.FindAsync(origin, cancellationToken);
        if (file is null || now - file.FetchedAt >= KeptFor)
        {
            if (await ReadAsync(new Uri(url, "/robots.txt"), fetch, cancellationToken) is not { } text)
            {
                unreadable[origin] = clock.GetUtcNow();
                return null;
            }

            file = new RobotsFile(origin, text, clock.GetUtcNow());
            await store.SaveAsync(file, cancellationToken);
        }

        return RobotsRules.Parse(file.Text, "Fonti");
    }

    private static async Task<string?> ReadAsync(Uri url, Func<Uri, Task<FetchResult>> fetch, CancellationToken cancellationToken)
    {
        try
        {
            await using var result = await fetch(url);
            var buffer = new byte[(int)Math.Min(MostRead, result.Body.Length)];
            await result.Body.ReadExactlyAsync(buffer, cancellationToken);
            return Encoding.UTF8.GetString(buffer);
        }
        catch (FetchException failure) when (failure.Status is 404 or 410)
        {
            return string.Empty;
        }
        catch (FetchException)
        {
            return null;
        }
    }
}
