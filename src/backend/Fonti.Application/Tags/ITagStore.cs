using Fonti.Domain.Tags;

namespace Fonti.Application.Tags;

/// <summary>
/// Keeps the owner's tags, and which sources, job runs and campaigns hold them, in the catalog (L2-077).
/// A source's tags are also read and changed through its <c>Source</c>: both are the same assignments.
/// </summary>
public interface ITagStore
{
    /// <summary>Every tag, by name, with how many records of each kind hold it. A tag that nothing holds is listed too.</summary>
    Task<IReadOnlyList<TagUse>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The record's tags, in the order they were assigned.</summary>
    Task<IReadOnlyList<Tag>> OfAsync(RecordKind kind, string recordId, CancellationToken cancellationToken);

    /// <summary>
    /// Assigns the tag with that name, however it is spelled, adding the tag if there is none.
    /// A tag the record holds already changes nothing.
    /// </summary>
    /// <param name="name">A name that <see cref="Tag.NameOf"/> accepts.</param>
    /// <returns>Why it was refused, or null.</returns>
    Task<string?> AssignAsync(RecordKind kind, string recordId, string name, CancellationToken cancellationToken);

    /// <summary>Takes the tag off the record. The tag stays in the catalog, even with nothing left that holds it.</summary>
    Task UnassignAsync(RecordKind kind, string recordId, int tagNumber, CancellationToken cancellationToken);
}

/// <summary>A tag and how many records of each kind hold it.</summary>
public sealed record TagUse(Tag Tag, int Sources, int Jobs, int Campaigns);
