using Fonti.Domain.Campaigns;

namespace Fonti.Application.Campaigns;

/// <summary>
/// What a campaign step may still use of the day's budget, and what it has used (L2-046). It follows
/// the step through every await, so the HTTP client and the model count against it without being told.
/// </summary>
public sealed class UsageMeter(long requestsLeft, long tokensLeft)
{
    private static readonly AsyncLocal<UsageMeter?> Ambient = new();

    private int requests;
    private long tokens;

    public static UsageMeter? Current => Ambient.Value;

    public int Requests => requests;

    public long Tokens => Interlocked.Read(ref tokens);

    /// <summary>The step was stopped because the day's budget ran out.</summary>
    public bool Spent { get; private set; }

    /// <summary>Counts a request that is about to be sent.</summary>
    /// <exception cref="BudgetSpentException">The day's requests are used up, so it must not be sent.</exception>
    public void CountRequest()
    {
        if (Interlocked.Increment(ref requests) > requestsLeft)
        {
            Interlocked.Decrement(ref requests);
            Spent = true;
            throw new BudgetSpentException();
        }
    }

    /// <summary>Asked before a question to the model.</summary>
    /// <exception cref="BudgetSpentException">The day's tokens are used up, so it must not be asked.</exception>
    public void BeforeQuestion()
    {
        if (Tokens >= tokensLeft)
        {
            Spent = true;
            throw new BudgetSpentException();
        }
    }

    /// <summary>The tokens an answer used, input and output.</summary>
    public void CountTokens(long used) => Interlocked.Add(ref tokens, used);

    /// <summary>Makes this the meter of the calling async flow and everything it awaits.</summary>
    public static void Use(UsageMeter meter) => Ambient.Value = meter;
}

/// <summary>A campaign has used its requests or tokens for the local day (L2-046).</summary>
public sealed class BudgetSpentException() : FontiException(Campaign.WaitingForBudget);
