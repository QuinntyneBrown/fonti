using System.Globalization;
using System.Text.Json;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>One value of a filter, or with <paramref name="Not"/> a value to leave out (L2-066).</summary>
public sealed record FilterValue(string Value, bool Not);

/// <summary>
/// What the Sources screen asks for, read from its address (L2-065 to L2-067): a tab, a search,
/// filters, a sort, a grouping and a page. The same words choose the sources of a bulk action
/// and of an export, so that "every source that matches" means the same everywhere.
/// </summary>
public sealed record SourceCriteria
{
    /// <summary>Filters that hold one or more values, each of which can be turned into "not" with a leading "!".</summary>
    public static readonly IReadOnlyList<string> FilterKeys =
        ["state", "type", "topic", "category", "health", "visibility", "favourite", "troubleshooting", "tag", "collection", "rating", "domain", "access"];

    /// <summary>The fields a list can be grouped by (L2-067).</summary>
    public static readonly IReadOnlyList<string> GroupKeys =
        ["state", "type", "health", "visibility", "topic", "domain", "tag", "collection", "rating"];

    /// <summary>The fields a list can be sorted by; a leading "-" sorts down (L2-067).</summary>
    public static readonly IReadOnlyList<string> SortKeys = ["name", "score", "rating", "found", "ran", "failures", "events"];

    private static readonly Dictionary<string, IReadOnlyList<string>> Allowed = new()
    {
        ["state"] = Names<SourceState>(),
        ["type"] = Names<SourceType>(),
        ["health"] = Names<SourceHealthState>(),
        ["visibility"] = Names<Visibility>(),
        ["access"] = Names<SourceAccess>(),
        ["favourite"] = ["true", "false"],
        ["troubleshooting"] = ["true", "false"],
        ["rating"] = ["1", "2", "3", "4", "5", "none"],
    };

    public SourceTab Tab { get; init; }

    public SourceSearch Search { get; init; } = SourceSearch.None;

    public int Page { get; init; } = 1;

    /// <summary>Each filter in use, by key: a source matches any of its values and none of its "not" values.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<FilterValue>> Filters { get; init; } = new Dictionary<string, IReadOnlyList<FilterValue>>();

    public int? ScoreMin { get; init; }

    public int? ScoreMax { get; init; }

    public DateTimeOffset? FoundFrom { get; init; }

    public DateTimeOffset? FoundTo { get; init; }

    public DateTimeOffset? RanFrom { get; init; }

    public DateTimeOffset? RanTo { get; init; }

    /// <summary>One of <see cref="ChangeKeys"/>: the sources that changed that way since <see cref="Since"/> (L2-073).</summary>
    public string? Changed { get; init; }

    public DateTimeOffset? Since { get; init; }

    public static readonly IReadOnlyList<string> ChangeKeys = ["found", "attention", "recovered", "scoreMoved"];

    /// <summary>One of <see cref="SortKeys"/>, or null for the default: the order they were found in, or a collection's own order.</summary>
    public string? Sort { get; init; }

    public bool Descending { get; init; }

    /// <summary>The ranges in use, as filters to name when nothing matches.</summary>
    public IEnumerable<string> RangesInUse =>
        new[] { ("score", ScoreMin is not null || ScoreMax is not null), ("found", FoundFrom is not null || FoundTo is not null), ("ran", RanFrom is not null || RanTo is not null), ("changed", Changed is not null) }
            .Where(r => r.Item2).Select(r => r.Item1);

    /// <summary>The collection whose own order the list follows: the one collection chosen, with no sort.</summary>
    public string? OrderedBy =>
        Sort is null && Filters.TryGetValue("collection", out var values) && values is [{ Not: false } only] ? only.Value : null;

    /// <summary>Reads the criteria from an address's query.</summary>
    /// <exception cref="InvalidInputException">A value is not one the key takes.</exception>
    public static SourceCriteria Parse(Func<string, string?> get)
    {
        var tabName = get("tab");
        if (!Enum.TryParse<SourceTab>(string.IsNullOrEmpty(tabName) ? nameof(SourceTab.All) : tabName, ignoreCase: true, out var tab) || !Enum.IsDefined(tab) || int.TryParse(tabName, out _))
        {
            throw new InvalidInputException("No such tab. Use all, approved, attention, review, rejected or retired.");
        }

        var filters = new Dictionary<string, IReadOnlyList<FilterValue>>();
        foreach (var key in FilterKeys)
        {
            if (get(key) is not { Length: > 0 } text)
            {
                continue;
            }

            var values = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(v => v.StartsWith('!') ? new FilterValue(v[1..], true) : new FilterValue(v, false))
                .Select(v => key == "tag" ? v with { Value = Source.TagNamed(v.Value) ?? v.Value.ToLowerInvariant() } : v)
                .ToList();
            if (Allowed.TryGetValue(key, out var allowed))
            {
                values = [.. values.Select(v => v with { Value = allowed.FirstOrDefault(a => a.Equals(v.Value, StringComparison.OrdinalIgnoreCase)) ?? throw NoSuch(key, allowed) })];
            }

            if (values.Count > 0)
            {
                filters[key] = values;
            }
        }

        var sort = get("sort");
        var descending = sort?.StartsWith('-') == true;
        var sortKey = descending ? sort![1..] : sort;
        if (!string.IsNullOrEmpty(sortKey) && !SortKeys.Contains(sortKey))
        {
            throw NoSuch("sort", SortKeys);
        }

        var changed = get("changed");
        var since = Time(get("since"));
        if (!string.IsNullOrEmpty(changed) && (!ChangeKeys.Contains(changed) || since is null))
        {
            throw new InvalidInputException($"Use changed with one of {string.Join(", ", ChangeKeys)}, and since with a time.");
        }

        return new SourceCriteria
        {
            Tab = tab,
            Changed = string.IsNullOrEmpty(changed) ? null : changed,
            Since = string.IsNullOrEmpty(changed) ? null : since,
            Search = SourceSearch.Parse(get("search")),
            Page = int.TryParse(get("page"), NumberStyles.None, CultureInfo.InvariantCulture, out var page) && page > 0 ? page : 1,
            Filters = filters,
            ScoreMin = Score(get("scoreMin")),
            ScoreMax = Score(get("scoreMax")),
            FoundFrom = Time(get("foundFrom")),
            FoundTo = Time(get("foundTo")),
            RanFrom = Time(get("ranFrom")),
            RanTo = Time(get("ranTo")),
            Sort = string.IsNullOrEmpty(sortKey) ? null : sortKey,
            Descending = descending,
        };
    }

    /// <summary>Reads the criteria from a query string such as "tag=library&amp;sort=-score".</summary>
    public static SourceCriteria Parse(string? query)
    {
        var values = (query ?? "").TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .GroupBy(pair => Uri.UnescapeDataString(pair[0].Replace('+', ' ')))
            .ToDictionary(g => g.Key, g => g.Select(pair => pair.Length > 1 ? Uri.UnescapeDataString(pair[1].Replace('+', ' ')) : "").Last());
        return Parse(key => values.GetValueOrDefault(key));
    }

    /// <summary>Only the filters, without the search, the ranges, the tab or the page: to count each filter alone.</summary>
    public SourceCriteria Only(string filter) => new()
    {
        Filters = Filters.Where(f => f.Key == filter).ToDictionary(f => f.Key, f => f.Value),
        ScoreMin = filter == "score" ? ScoreMin : null,
        ScoreMax = filter == "score" ? ScoreMax : null,
        FoundFrom = filter == "found" ? FoundFrom : null,
        FoundTo = filter == "found" ? FoundTo : null,
        RanFrom = filter == "ran" ? RanFrom : null,
        RanTo = filter == "ran" ? RanTo : null,
        Changed = filter == "changed" ? Changed : null,
        Since = filter == "changed" ? Since : null,
    };

    public static string NameOf<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    private static IReadOnlyList<string> Names<T>()
        where T : struct, Enum => [.. Enum.GetValues<T>().Select(NameOf)];

    private static InvalidInputException NoSuch(string key, IReadOnlyList<string> allowed) =>
        new($"No such {key}. Use {string.Join(", ", allowed)}.");

    private static int? Score(string? text) =>
        string.IsNullOrEmpty(text) ? null
        : int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var score) && score <= 100 ? score
        : throw new InvalidInputException("A score is from 0 to 100.");

    private static DateTimeOffset? Time(string? text) =>
        string.IsNullOrEmpty(text) ? null
        : DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time
        : throw new InvalidInputException("Give a date such as 2026-12-18.");
}

/// <summary>How a source is doing, for filters and groups (L2-066).</summary>
public enum SourceHealthState
{
    Working,
    Failing,
    Attention,
    NeverRun,
}
