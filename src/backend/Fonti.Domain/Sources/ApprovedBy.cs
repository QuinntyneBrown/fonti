namespace Fonti.Domain.Sources;

/// <summary>Who let a source run.</summary>
public enum ApprovedBy
{
    Owner,

    /// <summary>It passed every rule of its profile's automatic approval (L2-048).</summary>
    Rule,
}
