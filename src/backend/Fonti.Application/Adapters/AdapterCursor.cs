namespace Fonti.Application.Adapters;

/// <summary>
/// Where an adapter's last successful run stopped, such as the newest item's date or the last page
/// token, and where this run stopped (L2-019). The job saves <see cref="Next"/> only if it succeeds.
/// </summary>
public sealed class AdapterCursor(string? saved)
{
    public string? Saved { get; } = saved;

    /// <summary>Set when the adapter has read every item: what it chose, or the saved cursor if it chose none.</summary>
    public string? Next { get; set; }
}
