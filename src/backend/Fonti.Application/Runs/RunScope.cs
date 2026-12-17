namespace Fonti.Application.Runs;

/// <summary>
/// The run that the current work belongs to. It follows the work through every await, so the HTTP
/// client can count a run's requests without being told which run it serves.
/// </summary>
public sealed class RunScope
{
    private static readonly AsyncLocal<RunScope?> Ambient = new();

    private int requests;

    public static RunScope? Current => Ambient.Value;

    public int Requests => requests;

    public void CountRequest() => Interlocked.Increment(ref requests);

    internal static RunScope Begin() => Ambient.Value = new RunScope();
}
