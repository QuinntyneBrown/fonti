using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Fonti.Application.Discovery;
using Fonti.Application.Fetching;
using Fonti.Application.Sources;
using Fonti.Domain;
using Fonti.Domain.Sources;

namespace Fonti.Agent.Discovery;

/// <summary>
/// Searches the web, opens each promising result once through the polite client and has the model
/// judge it. The model only describes pages. Every address it gives is requested before it is
/// proposed, and every item it names must be in the page.
/// </summary>
public sealed partial class DiscoveryAgent(ILanguageModel model, IPoliteHttpClient http, ITermsReader terms, TimeProvider clock) : IDiscoveryAgent
{
    private const int SearchesForATopic = 6;
    private const int SearchesForAPlannedQuery = 1;
    private const int MostBetterSources = 3;
    private const int MostItems = 5;

    public async IAsyncEnumerable<Finding> DiscoverAsync(DiscoveryBrief brief, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        HashSet<string> seen = [];
        foreach (var search in brief.Searches)
        {
            foreach (var (hit, isPlatform) in await SearchAsync(brief, search, seen, cancellationToken))
            {
                await foreach (var finding in CheckAsync(brief, hit, isPlatform, seen, cancellationToken))
                {
                    yield return finding;
                }
            }
        }
    }

    /// <summary>The new results worth opening. An organisation's own pages come before event platforms (L2-043).</summary>
    private async Task<IEnumerable<(SearchHit Hit, bool IsPlatform)>> SearchAsync(
        DiscoveryBrief brief, DiscoverySearch search, HashSet<string> seen, CancellationToken cancellationToken)
    {
        var searches = search.LookingFor is null ? SearchesForATopic : SearchesForAPlannedQuery;
        var hits = (await model.SearchAsync(Questions.Search(brief, search), searches, cancellationToken))
            .Where(hit => IsWeb(hit.Url) && seen.Add(UrlNormalizer.Canonicalize(hit.Url)))
            .ToList();
        if (hits.Count == 0)
        {
            return [];
        }

        var choice = (await model.AskAsync(Questions.Choose(brief, search, hits), cancellationToken)).As<Choice>();
        return (choice?.Pages ?? [])
            .Where(page => page.Number >= 1 && page.Number <= hits.Count)
            .DistinctBy(page => page.Number)
            .OrderBy(page => page.Platform)
            .Select(page => (hits[page.Number - 1], page.Platform));
    }

    /// <summary>Checks a page and the feeds and APIs it points to. If one of those will do, the page is only its origin (L2-025).</summary>
    private async IAsyncEnumerable<Finding> CheckAsync(
        DiscoveryBrief brief, SearchHit hit, bool isPlatform, HashSet<string> seen, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var (page, failure) = await ReadAsync(hit.Url, cancellationToken);
        if (page is null)
        {
            yield return failure!.NeedsSignIn
                ? Finding.NeedsSignIn(new Source(hit.Title, hit.Url, SourceType.Html) { Access = SourceAccess.SignIn, FoundAt = clock.GetUtcNow() }, clock.GetUtcNow())
                : Finding.Rejected(hit.Url, failure.Message);
            yield break;
        }

        var sampledAt = clock.GetUtcNow();
        var judgement = await JudgeAsync(brief, page, cancellationToken);
        if (judgement is not { Useful: true })
        {
            yield return Finding.Rejected(hit.Url, WhyNotUseful(judgement));
            yield break;
        }

        var hasBetter = false;
        foreach (var better in page.Type == SourceType.Html ? (judgement.Better ?? []).Take(MostBetterSources) : [])
        {
            if (Resolve(page.Url, better.Url) is not { } url || !seen.Add(UrlNormalizer.Canonicalize(url)))
            {
                continue;
            }

            var finding = await CheckBetterAsync(brief, better, url, page.Url, cancellationToken);
            if (isPlatform || judgement.Platform)
            {
                finding = await CheckPlatformTermsAsync(finding, cancellationToken);
            }

            hasBetter |= finding.Rejection is null;
            yield return finding;
        }

        if (hasBetter)
        {
            yield break;
        }

        yield return isPlatform || judgement.Platform
            ? Finding.Rejected(hit.Url, "An event platform is read only through its official API")
            : Describe(page, judgement, sampledAt, hit.Url, hit.Title);
    }

    /// <summary>A platform is not proposed if its terms forbid automated access (L2-043). If they are unclear, the owner decides.</summary>
    private async Task<Finding> CheckPlatformTermsAsync(Finding finding, CancellationToken cancellationToken)
    {
        if (finding is not { Rejection: null, Source: { TermsUrl: { } url } api } || await terms.ReadAsync(url, cancellationToken) is not { } reading)
        {
            return finding;
        }

        api.RecordTerms(reading);
        return reading.Verdict == TermsVerdict.Forbids ? Finding.Rejected(finding.Url, $"Its terms {reading.Verdict.Words()}") : finding;
    }

    private async Task<Finding> CheckBetterAsync(
        DiscoveryBrief brief, BetterSource better, Uri url, Uri origin, CancellationToken cancellationToken)
    {
        var claimed = new Source(OrElse(better.Name, url.Host), url, TypeNamed(better.Type))
        {
            Description = Text(better.Description),
            Reason = Text(better.Reason),
            TermsUrl = Resolve(origin, better.TermsUrl),
            RateLimit = Text(better.RateLimit),
            Origin = origin,
            Access = better.Access == SourceAccess.ApiKey.KebabName() ? SourceAccess.ApiKey : SourceAccess.SignIn,
            RobotsVerdict = Allowed(url),
            FoundAt = clock.GetUtcNow(),
        };
        var (page, failure) = await ReadAsync(url, cancellationToken);
        if (page is null)
        {
            // An API that answers "who are you?" was reached. One that shows a bot check was not.
            var asksForKey = failure is { NeedsSignIn: true } or { Failure: FetchFailure.Refused, Status: 400 or 403 };
            return asksForKey && claimed.Access == SourceAccess.ApiKey ? Finding.Candidate(claimed)
                : failure!.NeedsSignIn ? Finding.NeedsSignIn(claimed, clock.GetUtcNow())
                : Finding.Rejected(url, failure.Message);
        }

        var sampledAt = clock.GetUtcNow();
        var judgement = await JudgeAsync(brief, page, cancellationToken);
        var finding = judgement is { Useful: true }
            ? Describe(page, judgement, sampledAt, url, claimed.Name, better, origin)
            : Finding.Rejected(url, WhyNotUseful(judgement));

        // Some APIs answer a request without a key with a page that says so.
        return finding.Source is null && claimed.Access == SourceAccess.ApiKey && page.Type == SourceType.JsonApi ? Finding.Candidate(claimed) : finding;
    }

    /// <summary>A candidate with its sample, if the page holds any of the items the model named.</summary>
    private static Finding Describe(
        Page page, Judgement judgement, DateTimeOffset sampledAt, Uri entryUrl, string title, BetterSource? claimed = null, Uri? origin = null)
    {
        var type = page.Type == SourceType.JsonApi && claimed?.Type == SourceType.Graphql.KebabName() ? SourceType.Graphql : page.Type;
        var needsSignIn = judgement.Access == SourceAccess.SignIn.KebabName();
        var sample = needsSignIn ? [] : Sample(page, judgement.Items ?? []);
        var source = new Source(OrElse(judgement.Name, title), entryUrl, type)
        {
            Description = Text(judgement.Description),
            Reason = Text(judgement.Reason),
            TermsUrl = Resolve(page.Url, judgement.TermsUrl) ?? (origin is null ? null : Resolve(origin, claimed?.TermsUrl)),
            RateLimit = Text(judgement.RateLimit) ?? Text(claimed?.RateLimit),
            Origin = origin,
            Access = needsSignIn ? SourceAccess.SignIn : SourceAccess.Open,
            RobotsVerdict = Allowed(entryUrl),
            Sample = sample,
            SampledAt = sampledAt,
            FoundAt = sampledAt,
        };
        return needsSignIn ? Finding.NeedsSignIn(source, sampledAt)
            : sample.Count == 0 ? Finding.Rejected(entryUrl, "It has no items")
            : Finding.Candidate(source);
    }

    private static List<SampleItem> Sample(Page page, IEnumerable<JudgedItem> items)
    {
        return
        [
            .. items.Where(item => page.Holds(item.Title))
                .Take(MostItems)
                .Select(item => new SampleItem(Text(item.Title)!, Time(item.Start), Text(item.Venue), Resolve(page.Url, item.Url)?.AbsoluteUri, item.Fits)),
        ];
    }

    private async Task<(Page? Page, FetchException? Failure)> ReadAsync(Uri url, CancellationToken cancellationToken)
    {
        try
        {
            await using var result = await http.FetchAsync(new FetchRequest(url), cancellationToken);
            return (await PageReader.ReadAsync(result, cancellationToken), null);
        }
        catch (FetchException failure)
        {
            return (null, failure);
        }
    }

    private async Task<Judgement?> JudgeAsync(DiscoveryBrief brief, Page page, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(page.Text)
            ? new Judgement { Reason = "It has no text to read" }
            : (await model.AskAsync(Questions.Judge(brief, page), cancellationToken)).As<Judgement>();

    private static string WhyNotUseful(Judgement? judgement) =>
        judgement is null ? "The language model could not judge it" : OrElse(judgement.Reason, "It is not about the topic");

    // The client asks robots.txt before every request, so an address that answered is allowed.
    private static string Allowed(Uri url) => Source.RobotsAllow + url.AbsolutePath;

    private static SourceType TypeNamed(string? name) =>
        EnumNames.All<SourceType>().Contains(name) ? EnumNames.Parse<SourceType>(name!) : SourceType.JsonApi;

    private static Uri? Resolve(Uri page, string? url) =>
        !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(page, url, out var resolved) && IsWeb(resolved) ? resolved : null;

    private static bool IsWeb(Uri url) => url is { IsAbsoluteUri: true, Scheme: "http" or "https" };

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string OrElse(string? value, string other) => Text(value) ?? other;

    /// <summary>A time without an offset could mean any zone, so it is not kept.</summary>
    private static DateTimeOffset? Time(string? value) =>
        value is not null && HasOffset().IsMatch(value)
        && DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var time)
            ? time
            : null;

    [GeneratedRegex(@"T\d{2}:\d{2}.*(Z|[+-]\d{2}:?\d{2})$")]
    private static partial Regex HasOffset();
}
