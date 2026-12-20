namespace Fonti.Application.Settings;

/// <summary>What config.json holds. It never holds a secret, only the name of its variable.</summary>
public sealed record FontiSettings
{
    /// <summary>The email or web address sites can use to reach the owner. No request is made without it.</summary>
    public string? Contact { get; init; }

    /// <summary>The least time between two requests to one host.</summary>
    public double DelaySeconds { get; init; } = 1;

    /// <summary>The most requests a campaign makes in one local day.</summary>
    public int MaxRequestsPerDay { get; init; } = 20_000;

    public string AgentQueue { get; init; } = "here";

    public string TuttiAddress { get; init; } = "https://tutti.local";

    public string TuttiFallback { get; init; } = "wait";

    public string Model { get; init; } = "claude-sonnet-5-5";


    /// <summary>The most language-model tokens used in one local day.</summary>
    public int MaxTokensPerDay { get; init; } = 2_000_000;

    /// <summary>The databases fonti import writes to (L2-022).</summary>
    public IReadOnlyList<Imports.ImportTarget> Targets { get; init; } = [];
}
