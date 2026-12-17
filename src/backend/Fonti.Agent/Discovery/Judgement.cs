using System.Text.Json;

namespace Fonti.Agent.Discovery;

/// <summary>Which search results the model wants to check.</summary>
internal sealed record Choice(IReadOnlyList<ChosenPage>? Pages);

internal sealed record ChosenPage(int Number, bool Platform);

/// <summary>What the model says about a page. It is a claim, and is checked before it is used.</summary>
internal sealed record Judgement
{
    public bool Useful { get; init; }

    public bool Platform { get; init; }

    public string? Access { get; init; }

    public string? Name { get; init; }

    public string? Description { get; init; }

    public string? Reason { get; init; }

    public string? TermsUrl { get; init; }

    public string? RateLimit { get; init; }

    public IReadOnlyList<JudgedItem>? Items { get; init; }

    public IReadOnlyList<BetterSource>? Better { get; init; }
}

internal sealed record JudgedItem(string? Title, string? Start, string? Venue, string? Url, bool? Fits);

/// <summary>What the model says of terms of use, and the sentence it says so from.</summary>
internal sealed record TermsAnswer(string? Verdict, string? Sentence);

/// <summary>A feed or an API that a page points to.</summary>
internal sealed record BetterSource
{
    public string? Url { get; init; }

    public string? Type { get; init; }

    public string? Access { get; init; }

    public string? Name { get; init; }

    public string? Description { get; init; }

    public string? Reason { get; init; }

    public string? TermsUrl { get; init; }

    public string? RateLimit { get; init; }
}

internal static class Answers
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>The answer as a type, or null if there is none or it does not fit.</summary>
    public static T? As<T>(this JsonElement? answer)
        where T : class
    {
        try
        {
            return answer?.Deserialize<T>(Format);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
