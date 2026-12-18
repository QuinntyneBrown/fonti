using System.Text.RegularExpressions;

namespace Fonti.Domain.Sources;

/// <summary>The owner's own marks on a source. Discovery, jobs and campaigns never change them (L2-063).</summary>
public sealed partial class Source
{
    public const string TagRule = "Use 1 to 40 letters, digits, spaces or hyphens.";
    public const int MostTags = 20;
    public const int LongestNote = 2000;
    public const int LongestReason = 200;
    public const string FixedEntry = "Marked fixed";

    private List<string> tags = [];
    private List<TroubleshootingEntry> troubleshootingLog = [];

    /// <summary>When discovery first found it, or null for a source found before Fonti kept the time.</summary>
    public DateTimeOffset? FoundAt { get; init; }

    /// <summary>When a run last worked after one or more that failed.</summary>
    public DateTimeOffset? RecoveredAt { get; private set; }

    public bool Favourite { get; private set; }

    /// <summary>From 1 to 5 stars, or null.</summary>
    public int? Rating { get; private set; }

    /// <summary>Lower case, in the order they were added.</summary>
    public IReadOnlyList<string> Tags => tags;

    public string? Note { get; private set; }

    public DateTimeOffset? NoteChangedAt { get; private set; }

    public Visibility Visibility { get; private set; }

    /// <summary>The score the owner set in place of the computed one (L2-064).</summary>
    public int? ScoreSetTo { get; private set; }

    public string? ScoreReason { get; private set; }

    /// <summary>The owner flagged it to troubleshoot (L2-072).</summary>
    public bool Troubleshooting { get; private set; }

    /// <summary>Until then it is left off the Troubleshoot screen.</summary>
    public DateTimeOffset? SnoozedUntil { get; private set; }

    /// <summary>Newest first. It stays when the flag is cleared.</summary>
    public IReadOnlyList<TroubleshootingEntry> TroubleshootingLog => troubleshootingLog;

    public OwnerMarks Marks => new(Favourite, Rating, [.. tags], Visibility, Troubleshooting, SnoozedUntil);

    /// <summary>The tag as it is kept, or null if it breaks the rule.</summary>
    public static string? TagNamed(string tag)
    {
        var kept = Spaces().Replace(tag.Trim(), " ").ToLowerInvariant();
        return TagPattern().IsMatch(kept) ? kept : null;
    }

    public void MarkFavourite(bool favourite) => Favourite = favourite;

    /// <returns>Why it was refused, or null.</returns>
    public string? Rate(int? stars)
    {
        if (stars is < 1 or > 5)
        {
            return "Rate it from 1 to 5 stars.";
        }

        Rating = stars;
        return null;
    }

    /// <returns>Why it was refused, or null. A tag the source has already is not an error.</returns>
    public string? Tag(string tag)
    {
        if (TagNamed(tag) is not { } kept)
        {
            return TagRule;
        }

        if (tags.Contains(kept))
        {
            return null;
        }

        if (tags.Count >= MostTags)
        {
            return $"A source can have at most {MostTags} tags.";
        }

        tags = [.. tags, kept];
        return null;
    }

    /// <returns>Null: removing a tag the source does not have changes nothing.</returns>
    public string? Untag(string tag)
    {
        if (TagNamed(tag) is { } kept)
        {
            tags = [.. tags.Where(t => t != kept)];
        }

        return null;
    }

    /// <summary>Keeps the note, or removes it if it is blank.</summary>
    /// <returns>Why it was refused, or null.</returns>
    public string? WriteNote(string? note, DateTimeOffset at)
    {
        if (note?.Length > LongestNote)
        {
            return "Keep the note to 2,000 characters.";
        }

        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        NoteChangedAt = Note is null ? null : at;
        return null;
    }

    public void SetVisibility(Visibility visibility) => Visibility = visibility;

    /// <summary>Sets the score the owner gives, or with null goes back to the computed one.</summary>
    /// <returns>Why it was refused, or null.</returns>
    public string? SetScore(int? score, string? reason)
    {
        if (score is null)
        {
            ScoreSetTo = null;
            ScoreReason = null;
            return null;
        }

        if (score is < 0 or > 100)
        {
            return "Give a score from 0 to 100.";
        }

        var why = reason?.Trim();
        if (string.IsNullOrEmpty(why) || why.Length > LongestReason)
        {
            return "Give a reason of 1 to 200 characters.";
        }

        ScoreSetTo = score;
        ScoreReason = why;
        return null;
    }

    /// <summary>Flags it to troubleshoot, logging the note if there is one.</summary>
    public void Flag(string? note, DateTimeOffset at)
    {
        Troubleshooting = true;
        if (!string.IsNullOrWhiteSpace(note))
        {
            LogTry(note, at);
        }
    }

    public void Unflag()
    {
        Troubleshooting = false;
        SnoozedUntil = null;
    }

    /// <returns>Why it was refused, or null.</returns>
    public string? LogTry(string note, DateTimeOffset at)
    {
        var text = note.Trim();
        if (text.Length is 0 or > LongestNote)
        {
            return "Write what you tried in 1 to 2,000 characters.";
        }

        troubleshootingLog = [new TroubleshootingEntry(at, text), .. troubleshootingLog];
        return null;
    }

    /// <summary>Leaves it off the Troubleshoot screen until then, or with null puts it back.</summary>
    public void Snooze(DateTimeOffset? until) => SnoozedUntil = until;

    /// <summary>The owner fixed it: the flag and the attention go, and the log says so (L2-072).</summary>
    public void MarkFixed(DateTimeOffset at)
    {
        ClearAttention();
        Unflag();
        troubleshootingLog = [new TroubleshootingEntry(at, FixedEntry), .. troubleshootingLog];
    }

    /// <summary>Puts back the marks taken before a bulk action: all of them, or only the one it changed (L2-070).</summary>
    public void Restore(OwnerMarks marks, MarkField? only = null)
    {
        if (only is null or MarkField.Favourite)
        {
            Favourite = marks.Favourite;
        }

        if (only is null or MarkField.Rating)
        {
            Rating = marks.Rating;
        }

        if (only is null or MarkField.Tags)
        {
            tags = [.. marks.Tags];
        }

        if (only is null or MarkField.Visibility)
        {
            Visibility = marks.Visibility;
        }

        if (only is null or MarkField.Troubleshooting)
        {
            Troubleshooting = marks.Troubleshooting;
        }

        if (only is null or MarkField.Troubleshooting or MarkField.Snooze)
        {
            SnoozedUntil = marks.SnoozedUntil;
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^[\p{L}\p{N}][\p{L}\p{N} \-]{0,39}$")]
    private static partial Regex TagPattern();
}
