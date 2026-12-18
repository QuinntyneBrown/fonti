using Fonti.Application.Campaigns;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fonti.Agent;

namespace Fonti.Testing;

/// <summary>
/// A language model that gives the answers a test sets. Unless told otherwise, it checks every
/// search result, in order, and finds nothing useful on a page.
/// </summary>
public sealed class FakeLanguageModel : ILanguageModel
{
    private readonly Dictionary<string, object> judgements = [];
    private readonly Dictionary<string, object> verdicts = [];
    private readonly List<SearchHit> hits = [];
    private readonly Queue<object> adapters = [];
    private readonly Dictionary<string, (string? Category, string? Area)> placements = [];

    public List<ModelQuestion> Searches { get; } = [];

    public List<ModelQuestion> Questions { get; } = [];

    /// <summary>Addresses it takes for event platforms when it chooses among search results.</summary>
    public HashSet<string> Platforms { get; } = [];

    /// <summary>Called before each answer about a page. Throw from it to fail, or move a clock.</summary>
    public Action<string> OnPage { get; set; } = _ => { };

    public Action OnSearch { get; set; } = () => { };

    /// <summary>Adds a result to every search, and what the model says of the page when it reads it.</summary>
    public FakeLanguageModel Finds(string url, object? judgement = null)
    {
        hits.Add(new SearchHit(new Uri(url), $"Title of {url}"));
        return judgement is null ? this : Judges(url, judgement);
    }

    public FakeLanguageModel Judges(string url, object judgement)
    {
        judgements[url] = judgement;
        return this;
    }

    /// <summary>What the model says of the terms of use at an address. Otherwise it finds them unclear.</summary>
    public FakeLanguageModel Reads(string termsUrl, string verdict, string sentence)
    {
        verdicts[termsUrl] = new { verdict, sentence };
        return this;
    }

    /// <summary>Adapter code and the items it expects, for the next request to write an adapter. The last one is given again.</summary>
    public FakeLanguageModel Writes(string code, params object[] expected)
    {
        adapters.Enqueue(new { code, expected });
        return this;
    }

    /// <summary>
    /// Where the model places an event with this title: a category ID or null for none, and a
    /// municipality, "Online", "Outside" or null. Otherwise it takes the first category and does not know the area.
    /// </summary>
    public FakeLanguageModel Sorts(string title, string? category, string? area = null)
    {
        placements[title] = (category, area);
        return this;
    }

    /// <summary>The tokens each answer uses, counted against a campaign's budget as the real model's are.</summary>
    public long TokensPerAnswer { get; set; }

    public Task<IReadOnlyList<SearchHit>> SearchAsync(ModelQuestion question, int searches, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Spend();
        Searches.Add(question);
        OnSearch();
        return Task.FromResult<IReadOnlyList<SearchHit>>([.. hits]);
    }

    public Task<JsonElement?> AskAsync(ModelQuestion question, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Spend();
        Questions.Add(question);
        var data = JsonNode.Parse(question.Data)!;
        if (data["results"] is JsonArray results)
        {
            return Answer(new
            {
                pages = results.Select(r => new { number = (int)r!["number"]!, platform = Platforms.Contains((string)r["url"]!) }),
            });
        }

        if (data["terms"] is { } terms)
        {
            return Answer(verdicts.GetValueOrDefault((string)terms["url"]!, new { verdict = "unclear", sentence = "" }));
        }

        if (data["events"] is JsonArray events)
        {
            var first = (string)data["profile"]!["categories"]![0]!["id"]!;
            return Answer(new
            {
                events = events.Select(e =>
                {
                    var (category, area) = placements.GetValueOrDefault((string)e!["title"]! ?? string.Empty, (first, null));
                    return new { number = (int)e["number"]!, category = category ?? "none", area = area ?? "unknown" };
                }),
            });
        }

        if (data["fixture"] is not null)
        {
            return Answer(adapters.Count > 1 ? adapters.Dequeue() : adapters.TryPeek(out var last) ? last : new { code = "", expected = Array.Empty<object>() });
        }

        var url = (string)data["page"]!["url"]!;
        OnPage(url);
        return Answer(judgements.GetValueOrDefault(url, new { useful = false, reason = "Not about the topic" }));
    }

    private static Task<JsonElement?> Answer(object answer) => Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(answer));

    private void Spend()
    {
        UsageMeter.Current?.BeforeQuestion();
        UsageMeter.Current?.CountTokens(TokensPerAnswer);
    }
}
