namespace Fonti.Application.Adapters;

/// <summary>
/// What a job gives an adapter and gets back from it: where the last successful run stopped, such
/// as the newest item's date or the last page token, where this run stopped (L2-019), and how many
/// entries it could not read (L2-035). The job saves <see cref="Next"/> only if it succeeds.
/// </summary>
public sealed class AdapterProgress(string? saved)
{
    public string? Saved { get; } = saved;

    /// <summary>Set when the adapter has read every item: what it chose, or the saved cursor if it chose none.</summary>
    public string? Next { get; set; }

    /// <summary>The entries the adapter skipped because it could not read them.</summary>
    public int Unreadable { get; set; }
}
