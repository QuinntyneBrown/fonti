namespace Fonti.Domain.Sources;

/// <summary>One job's result, as the source's health sees it.</summary>
/// <param name="Items">The items the adapter read, before any were left out.</param>
/// <param name="Unreadable">The entries the adapter skipped because it could not read them.</param>
/// <param name="Complete">The adapter read the whole source: no 304, no --limit, and not a failure.</param>
/// <param name="Challenged">The source asked for a sign-in or a bot check (L2-026).</param>
public sealed record JobRun(DateTimeOffset StartedAt, bool Succeeded, int Items = 0, int Unreadable = 0, bool Complete = false, bool Challenged = false);

/// <summary>The rules that mark a source as needing attention (L2-035).</summary>
public static class SourceHealth
{
    public const string NoItems = "Returned no items";

    /// <summary>A campaign approved it but could not give it a working adapter or run its first job (L2-047).</summary>
    public const string NotSetUp = "Could not be set up";
    public const string Failing = "Failed 3 runs in a row";
    public const string Challenged = "The source asked for a sign-in or a bot check";
    public const int FailuresAllowed = 3;
    public const int GoodRunsBeforeEmpty = 3;

    /// <summary>The share of entries, in whole percent, that could not be read, if it is more than a tenth.</summary>
    public static int? UnreadableShare(JobRun run)
    {
        var entries = run.Items + run.Unreadable;
        return entries > 0 && run.Unreadable * 10 > entries ? (int)Math.Round(100.0 * run.Unreadable / entries, MidpointRounding.AwayFromZero) : null;
    }
}
