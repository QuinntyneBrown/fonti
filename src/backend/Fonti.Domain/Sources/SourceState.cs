namespace Fonti.Domain.Sources;

/// <summary>Where a source is in its life. Only an approved source can run.</summary>
public enum SourceState
{
    Proposed,
    Approved,
    Rejected,
    Retired,
}
