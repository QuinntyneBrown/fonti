using System.Text.RegularExpressions;
using Fonti.Domain.Events;
using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;

namespace Fonti.Application.Events;

/// <summary>Where the model places one item: a category ID, or null for none, and its area.</summary>
/// <param name="Area">A municipality of the profile, <see cref="Placement.Online"/>, <see cref="Outside"/>, or null if it cannot tell.</param>
public sealed record Sorting(string? CategoryId, string? Area)
{
    public const string Outside = "Outside";
}

/// <summary>Sorts items into a profile's categories and area, which needs judgement (L2-039, L2-040, L2-042).</summary>
public interface IEventSorter
{
    /// <returns>One sorting for each item, in the same order.</returns>
    Task<IReadOnlyList<Sorting>> SortAsync(Profile profile, IReadOnlyList<SourceItem> items, CancellationToken cancellationToken);
}

/// <summary>The events to write, and what was left out and why.</summary>
public sealed record Selection(IReadOnlyList<OggioEvent> Events, IReadOnlyDictionary<string, int> LeftOut, IReadOnlyList<string> Notes);

/// <summary>
/// Chooses which items become events (L2-039, L2-040, L2-042, L2-050). Rules that need no judgement
/// go first, so that the model is asked only about the items they keep.
/// </summary>
public sealed partial class EventSelection(IEventSorter sorter)
{
    /// <summary>Items the model sorts in one question.</summary>
    public const int Batch = 20;

    public async Task<Selection> SelectAsync(
        Source source, Profile? profile, IReadOnlyList<SourceItem> items, TimeZoneInfo zone, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Dictionary<string, int> leftOut = [];
        void Leave(string reason) => leftOut[reason] = leftOut.GetValueOrDefault(reason) + 1;

        HashSet<(string, DateTime)> seen = [];
        List<SourceItem> kept = [];
        foreach (var item in items)
        {
            if (Reason(item, profile, zone, now, seen) is { } reason)
            {
                Leave(reason);
            }
            else
            {
                kept.Add(item);
            }
        }

        var placements = profile is null ? [.. kept.Select(_ => (Placement.Unplaced, (string?)null))] : await PlaceAsync(profile, kept, cancellationToken);
        List<OggioEvent> events = [];
        List<string> notes = [];
        foreach (var (item, (placement, reason)) in kept.Zip(placements))
        {
            if (reason is not null)
            {
                Leave(reason);
                continue;
            }

            var (written, broken) = OggioEventMapper.Map(item, source.Id, source.EntryUrl, zone, placement);
            events.Add(written);
            notes.AddRange(broken);
        }

        return new Selection(events, leftOut, notes);
    }

    /// <summary>Why an item is left out before any judgement, or null to keep it.</summary>
    private static string? Reason(SourceItem item, Profile? profile, TimeZoneInfo zone, DateTimeOffset now, HashSet<(string, DateTime)> seen)
    {
        if (EventValues.Time(item.Start, zone) is not { } start)
        {
            return LeftOutBecause.Undated;
        }

        if (Last(EventValues.Time(item.End, zone) ?? start) <= now)
        {
            return LeftOutBecause.Ended;
        }

        if (profile is not null)
        {
            var text = $"{item.Title} {item.Description}";
            if (profile.ExcludedPhrases.Any(phrase => text.Contains(phrase, StringComparison.OrdinalIgnoreCase))
                || (profile.OldestAge is { } oldest && EventValues.Ages(item.Ages) is { } ages && ages.Min > oldest))
            {
                return LeftOutBecause.OutOfScope;
            }
        }

        // Oggio's duplicate rule: the same trimmed, case-insensitive title and the same start minute in UTC (Oggio L2-270).
        var at = start.At.UtcDateTime;
        var minute = new DateTime(at.Year, at.Month, at.Day, at.Hour, at.Minute, 0, DateTimeKind.Utc);
        return seen.Add(((item.Title ?? item.Key).Trim().ToLowerInvariant(), minute)) ? null : LeftOutBecause.Duplicate;
    }

    /// <summary>When an event is over. A date alone lasts the whole day, and an event without an end is over once it starts.</summary>
    private static DateTimeOffset Last(EventTime time) => time.HasTime ? time.At : time.At.AddDays(1);

    /// <summary>Each item's placement, or the reason it is left out.</summary>
    private async Task<List<(Placement Placement, string? Reason)>> PlaceAsync(Profile profile, List<SourceItem> items, CancellationToken cancellationToken)
    {
        List<(Placement, string?)> placed = [];
        foreach (var batch in items.Chunk(Batch))
        {
            var sortings = await sorter.SortAsync(profile, batch, cancellationToken);
            foreach (var (item, sorting) in batch.Zip(sortings))
            {
                var category = profile.Categories.FirstOrDefault(c => c.Id == sorting.CategoryId);
                var area = Municipality(item.Venue, profile) ?? Area(sorting.Area, profile);
                placed.Add(
                    category is null ? (Placement.Unplaced, LeftOutBecause.OutOfScope)
                    : area == Sorting.Outside ? (Placement.Unplaced, LeftOutBecause.OutsideTheArea)
                    : (new Placement(category.Name, area), null));
            }
        }

        return placed;
    }

    /// <summary>The model's answer, if it is one the profile allows.</summary>
    private static string? Area(string? answer, Profile profile) =>
        answer is Sorting.Outside or Placement.Online
            ? answer
            : profile.Area.Municipalities.FirstOrDefault(m => string.Equals(m, answer, StringComparison.OrdinalIgnoreCase));

    /// <summary>A municipality that a part of the venue's address names, such as "Ajax" in "55 Harwood Ave S, Ajax, ON L1S 2H8".</summary>
    private static string? Municipality(string? venue, Profile profile) =>
        venue?.Split(',')
            .Select(part => Province().Replace(part, string.Empty).Trim())
            .Select(part => profile.Area.Municipalities.FirstOrDefault(m => string.Equals(m, part, StringComparison.OrdinalIgnoreCase)))
            .LastOrDefault(m => m is not null);

    /// <summary>A province and postal code after a municipality's name.</summary>
    [GeneratedRegex(@"\s+(?:ON|Ont\.?|Ontario)(?:\s+[A-Z]\d[A-Z]\s?\d[A-Z]\d)?\s*$|\s+[A-Z]\d[A-Z]\s?\d[A-Z]\d\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Province();
}
