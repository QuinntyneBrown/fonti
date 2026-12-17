using Fonti.Application.Discovery;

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

    /// <summary>The run's limits, if it has any.</summary>
    public DiscoveryBudget? Budget { get; set; }

    /// <summary>Counts a request that is about to be sent.</summary>
    /// <exception cref="DiscoveryLimitException">The run has reached its limit, so the request must not be sent.</exception>
    public void CountRequest()
    {
        if (Budget?.IsSpent(requests) == true)
        {
            throw new DiscoveryLimitException();
        }

        Interlocked.Increment(ref requests);
    }

    internal static RunScope Begin() => Ambient.Value = new RunScope();
}
