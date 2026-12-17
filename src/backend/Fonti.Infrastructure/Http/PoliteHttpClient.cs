using Fonti.Application.Fetching;
using Fonti.Application.Settings;

namespace Fonti.Infrastructure.Http;

/// <summary>
/// Reads sources politely. Every address, and every address it redirects to, passes the same
/// checks in the same order: it is public, robots.txt allows it, and its host's turn has come.
/// </summary>
public sealed class PoliteHttpClient(
    HttpTransport transport,
    ISettingsStore settingsStore,
    AddressGuard guard,
    IRobotsStore robotsStore,
    HostGate gate,
    IPause pause,
    TimeProvider clock,
    PoliteHttpOptions options) : IPoliteHttpClient
{
    private readonly RobotsPolicy robots = new(robotsStore, clock);

    public async Task<FetchResult> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        var settings = await settingsStore.LoadAsync(cancellationToken);
        if (settings.Contact is null)
        {
            throw new ContactRequiredException();
        }

        var ownersDelay = TimeSpan.FromSeconds(settings.DelaySeconds);
        return await FollowAsync(request, async url =>
        {
            var rules = await robots.RulesAsync(url, file => FollowAsync(new FetchRequest(file), _ => Task.FromResult(ownersDelay), cancellationToken), cancellationToken);
            return rules?.Allows(url.PathAndQuery) == true
                ? Longest(ownersDelay, rules.CrawlDelay ?? TimeSpan.Zero, request.Delay)
                : throw new FetchException(FetchFailure.BlockedByRobots, "Blocked by robots.txt");
        }, cancellationToken);
    }

    /// <summary>Reads the address and follows its redirects. The check allows an address and gives its host's delay.</summary>
    private async Task<FetchResult> FollowAsync(FetchRequest request, Func<Uri, Task<TimeSpan>> check, CancellationToken cancellationToken)
    {
        var url = request.Url;
        for (var redirects = 0; ; redirects++)
        {
            await guard.CheckAsync(url, cancellationToken);
            var delay = await check(url);
            var sameHost = Uri.Compare(url, request.Url, UriComponents.SchemeAndServer, UriFormat.UriEscaped, StringComparison.OrdinalIgnoreCase) == 0;
            var answer = await SendWithRetriesAsync(url, sameHost ? request : request with { Headers = new Dictionary<string, string>() }, delay, cancellationToken);
            if (answer.Result is { } result)
            {
                return result;
            }

            if (redirects == options.MaxRedirects)
            {
                throw new FetchException(FetchFailure.TooManyRedirects, $"The source redirected more than {options.MaxRedirects} times.");
            }

            if (ChallengeDetector.IsSignIn(answer.Redirect!) && !ChallengeDetector.IsSignIn(request.Url))
            {
                throw Challenged(Challenge.SignIn);
            }

            url = answer.Redirect!;
        }
    }

    private async Task<Answer> SendWithRetriesAsync(Uri url, FetchRequest request, TimeSpan delay, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            TimeSpan wait;
            try
            {
                return await SendAsync(url, request, delay, cancellationToken);
            }
            catch (FetchException failure) when (failure.IsTemporary && attempt < options.RetryWaits.Count)
            {
                wait = options.RetryWaits[attempt] + TimeSpan.FromSeconds(Random.Shared.NextDouble());
            }

            await pause.WaitAsync(wait, cancellationToken);
        }
    }

    private async Task<Answer> SendAsync(Uri url, FetchRequest request, TimeSpan delay, CancellationToken cancellationToken)
    {
        using var turn = await gate.EnterAsync(url.IdnHost, delay, cancellationToken);
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Get, url);
            foreach (var (name, value) in request.Headers)
            {
                message.Headers.TryAddWithoutValidation(name, value);
            }

            using var late = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            late.CancelAfter(options.Timeout);
            using var response = await transport.SendAsync(message, late.Token);
            late.CancelAfter(Timeout.InfiniteTimeSpan);
            return await ReadAsync(url, request, response, cancellationToken);
        }
        catch (OperationCanceledException late) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FetchException(FetchFailure.Timeout, $"{url.IdnHost} did not answer within {options.Timeout.TotalSeconds:0.##} seconds.", cause: late);
        }
        catch (HttpRequestException failure) when (failure.InnerException is FetchException refusal)
        {
            throw refusal;
        }
        catch (Exception failure) when (failure is HttpRequestException or IOException)
        {
            throw new FetchException(FetchFailure.ConnectionFailed, $"The connection to {url.IdnHost} failed: {failure.Message}", cause: failure);
        }
    }

    private async Task<Answer> ReadAsync(Uri url, FetchRequest request, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        if (status is 301 or 302 or 303 or 307 or 308 && response.Headers.Location is { } location)
        {
            return new Answer(null, new Uri(url, location));
        }

        var body = await BodyReader.ReadAsync(response.Content, request.MaxBytes, options.Timeout, cancellationToken);
        try
        {
            var challenge = await ChallengeDetector.DetectAsync(status, response.Headers, response.Content.Headers.ContentType?.MediaType, body, cancellationToken);
            if (challenge != Challenge.None)
            {
                throw Challenged(challenge, status);
            }

            if (!response.IsSuccessStatusCode && status != 304)
            {
                throw Refused(url, response);
            }

            var headers = response.Headers.Concat(response.Content.Headers)
                .ToDictionary(h => h.Key, h => string.Join(", ", h.Value), StringComparer.OrdinalIgnoreCase);
            return new Answer(new FetchResult(url, status, headers, body), null);
        }
        catch
        {
            await body.DisposeAsync();
            throw;
        }
    }

    private FetchException Refused(Uri url, HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        if (status is 429 or 503 && response.Headers.RetryAfter is { } asked)
        {
            var wait = asked.Delta ?? asked.Date - clock.GetUtcNow() ?? TimeSpan.Zero;
            if (wait > options.MaxRetryAfter)
            {
                return new FetchException(FetchFailure.WaitTooLong, $"{url.IdnHost} asked Fonti to wait more than {options.MaxRetryAfter.TotalMinutes:0} minutes.", status);
            }

            gate.Hold(url.IdnHost, wait);
        }

        return new FetchException(FetchFailure.Refused, $"{url.IdnHost} answered {status}.", status);
    }

    private static FetchException Challenged(Challenge challenge, int? status = null) =>
        new(FetchFailure.Challenged, ChallengeDetector.Message, status) { NeedsSignIn = challenge == Challenge.SignIn };

    private static TimeSpan Longest(params TimeSpan[] times) => times.Max();

    /// <summary>A result, or where to look instead.</summary>
    private sealed record Answer(FetchResult? Result, Uri? Redirect);
}
