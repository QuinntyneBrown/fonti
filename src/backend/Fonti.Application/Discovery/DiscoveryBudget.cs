namespace Fonti.Application.Discovery;

/// <summary>How many requests and how much time one discovery may use, from the moment it is made (L2-004).</summary>
public sealed class DiscoveryBudget(int maxRequests, TimeSpan maxTime, TimeProvider clock)
{
    private readonly long started = clock.GetTimestamp();

    public bool IsSpent(int requests) => requests >= maxRequests || clock.GetElapsedTime(started) >= maxTime;
}

/// <summary>A request was about to be made after the discovery had used its budget.</summary>
public sealed class DiscoveryLimitException() : FontiException("Stopped at the discovery limit.");
