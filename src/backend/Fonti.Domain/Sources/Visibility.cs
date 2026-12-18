namespace Fonti.Domain.Sources;

/// <summary>Whether what a source holds may be shared beyond the owner's computer (L2-074). The owner's record, not a control.</summary>
public enum Visibility
{
    Unknown,
    Public,

    /// <summary>For local use only, such as a source behind a sign-in, a paid subscription or a personal account.</summary>
    Private,
}
