using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>
/// Finds sources, job runs and campaigns by their tags (L2-079). Everything is filtered in the
/// catalog, before it is counted or paged (L2-060). A job is a run kept in Jobs.
/// </summary>
public interface IRecordFinder
{
    /// <summary>Which of these numbers are tags.</summary>
    Task<IReadOnlyList<int>> TagsAsync(IReadOnlyCollection<int> numbers, CancellationToken cancellationToken);

    /// <summary>Each tag's number by the name it is found by (<see cref="Tag.LookupOf"/>).</summary>
    Task<IReadOnlyDictionary<string, int>> TagNamesAsync(CancellationToken cancellationToken);

    /// <summary>How many records of each kind match.</summary>
    Task<RecordCounts> CountAsync(RecordQuery query, CancellationToken cancellationToken);

    /// <summary>The matching records of one kind: sources by name, jobs and campaigns from the newest.</summary>
    /// <param name="skip">How many matching records to pass over.</param>
    /// <param name="take">The most to return.</param>
    Task<IReadOnlyList<FoundRecord>> ListAsync(RecordQuery query, RecordKind kind, int skip, int take, CancellationToken cancellationToken);
}

/// <param name="Tags">What a record must satisfy.</param>
/// <param name="Text">Kept if a record's title, or the name of one of its tags, contains it, whatever its capitals; null for no text.</param>
/// <param name="ProfileNames">Each profile's name by its ID: a campaign is titled by its profile, which is a file. Empty when no title is asked about.</param>
public sealed record RecordQuery(TagCondition Tags, string? Text, IReadOnlyDictionary<string, string> ProfileNames);

/// <param name="Empty">The catalog holds no source, no job run and no campaign at all.</param>
public sealed record RecordCounts(int Sources, int Jobs, int Campaigns, bool Empty)
{
    public int Of(RecordKind kind) => kind switch
    {
        RecordKind.Source => Sources,
        RecordKind.Job => Jobs,
        _ => Campaigns,
    };
}

/// <summary>A record as a list of mixed kinds shows it.</summary>
/// <param name="Title">A source's name, a job's source's name or its run ID, a campaign's profile ID.</param>
/// <param name="Status">Such as needs-attention, proposed, succeeded, failed, running or stopped.</param>
/// <param name="Context">A source's address, a failed job's error, or which campaign it is, such as "Campaign 3".</param>
/// <param name="Count">The events a job wrote, or the sources a campaign found.</param>
/// <param name="At">When a job or a campaign started.</param>
/// <param name="Private">A source the owner marked private (L2-074).</param>
/// <param name="Tags">Its tags, in the order they were assigned.</param>
public sealed record FoundRecord(
    RecordKind Kind, string Id, string Title, string Status, string? Context, int? Count, DateTimeOffset? At, bool Private, IReadOnlyList<Tag> Tags);
