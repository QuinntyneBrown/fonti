namespace Fonti.Domain.Tags;

/// <summary>What a tag can be put on. A job is a run kept in Jobs, named by its run ID.</summary>
public enum RecordKind
{
    Source,
    Job,
    Campaign,
}

/// <summary>
/// One tag on one record. The record is named by its kind and its ID together, so a source and a
/// run whose IDs are the same never share an assignment (L2-077).
/// </summary>
public sealed class TagAssignment
{
    public TagAssignment(RecordKind kind, string recordId, Tag tag, int position)
    {
        Kind = kind;
        RecordId = recordId;
        Tag = tag;
        Position = position;
    }

    private TagAssignment()
    {
    }

    public RecordKind Kind { get; private set; }

    /// <summary>Such as src_0001, run_0001 or cmp_0001.</summary>
    public string RecordId { get; private set; } = "";

    public int TagNumber { get; private set; }

    public Tag Tag { get; private set; } = null!;

    /// <summary>Where the tag is among the record's tags, from 0.</summary>
    public int Position { get; set; }
}
