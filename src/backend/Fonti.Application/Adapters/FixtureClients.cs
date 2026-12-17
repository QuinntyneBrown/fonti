using System.Text;
using Fonti.Application.Fetching;
using Fonti.Application.Secrets;

namespace Fonti.Application.Adapters;

/// <summary>A fixture holds one response. A second request ends the reading there.</summary>
internal sealed class FixtureEndException() : Exception("The fixture holds one response.");

/// <summary>Makes one live request and keeps the response without credentials. The adapter reads what is kept.</summary>
internal sealed class RecordingClient(IPoliteHttpClient live, FixtureScrubber scrubber) : IPoliteHttpClient
{
    public (Uri Url, int Status, IReadOnlyDictionary<string, string> Headers, byte[] Body)? Recorded { get; private set; }

    public async Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        if (Recorded is not null)
        {
            throw new FixtureEndException();
        }

        await using var result = await live.FetchAsync(request, cancellationToken);
        using var body = new MemoryStream();
        await result.Body.CopyToAsync(body, cancellationToken);
        var recorded = (new Uri(scrubber.Url(request.Url)), result.Status, scrubber.Headers(result.Headers), Scrub(body.ToArray()));
        Recorded = recorded;
        return new FetchResult(new Uri(scrubber.Url(result.Url)), recorded.Status, recorded.Item3, new MemoryStream(recorded.Item4));
    }

    /// <summary>Text that is not UTF-8 is read one byte to a character, so that every other byte stays as it was.</summary>
    private byte[] Scrub(byte[] body)
    {
        var encoding = IsUtf8(body) ? Encoding.UTF8 : Encoding.Latin1;
        return encoding.GetBytes(scrubber.Text(encoding.GetString(body)));
    }

    private static bool IsUtf8(byte[] body)
    {
        try
        {
            _ = new UTF8Encoding(false, throwOnInvalidBytes: true).GetCharCount(body);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}

/// <summary>Answers from a fixture, and only the request that was recorded. Nothing reaches the network.</summary>
internal sealed class ReplayClient(Fixture fixture, FixtureScrubber scrubber) : IPoliteHttpClient
{
    private bool answered;

    public Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        if (answered)
        {
            throw new FixtureEndException();
        }

        var asked = scrubber.Url(request.Url);
        if (asked != fixture.Url.AbsoluteUri)
        {
            throw new AdapterException($"It asked for {asked}, but the fixture holds {fixture.Url.AbsoluteUri}.");
        }

        answered = true;
        return Task.FromResult(new FetchResult(fixture.Url, fixture.Status, fixture.Headers, new MemoryStream(fixture.Body)));
    }
}

/// <summary>Applies what the owner set for the source, such as the largest response to read (L2-029).</summary>
internal sealed class SourceClient(IPoliteHttpClient http, long maxBytes) : IPoliteHttpClient
{
    public Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken) =>
        http.FetchAsync(request with { MaxBytes = maxBytes }, cancellationToken);
}
