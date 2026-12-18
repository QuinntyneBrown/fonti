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

    /// <summary>Adds a tag that nothing holds yet, made by the owner now (L2-078).</summary>
    /// <param name="name">A name that <see cref="Tag.NameOf"/> accepts.</param>
    Task<TagChange> AddAsync(string name, TagColour colour, string? description, CancellationToken cancellationToken);

    /// <summary>
    /// Changes a tag's name, colour and description. Every record that holds it shows the change, and a
    /// saved view that filters by its old name filters by the new one, in the same save (L2-078).
    /// </summary>
    /// <returns>Null if there is no tag with that number.</returns>
    Task<TagChange?> ChangeAsync(int number, string name, TagColour colour, string? description, CancellationToken cancellationToken);

    /// <summary>Takes the tag off the record. The tag stays in the catalog, even with nothing left that holds it.</summary>
    Task UnassignAsync(RecordKind kind, string recordId, int tagNumber, CancellationToken cancellationToken);
}

/// <summary>A tag and how many records of each kind hold it.</summary>
public sealed record TagUse(Tag Tag, int Sources, int Jobs, int Campaigns);

/// <summary>What became of adding or changing a tag.</summary>
/// <param name="Saved">The tag as it is kept, or null if nothing was kept.</param>
/// <param name="TakenBy">The name of the other tag that has the name already, whatever its capitals.</param>
/// <param name="Refusal">The rule the description broke.</param>
public sealed record TagChange(Tag? Saved, string? TakenBy = null, string? Refusal = null);
