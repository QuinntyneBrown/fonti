namespace Fonti.Application.Fetching;

/// <summary>Why a request was refused or failed.</summary>
public enum FetchFailure
{
    /// <summary>The address is not a public http or https address.</summary>
    AddressRefused,
    BlockedByRobots,

    /// <summary>The site asked for a sign-in, a payment or proof of being human.</summary>
    Challenged,
    TooLarge,
    TooManyRedirects,

    /// <summary>The site asked for a longer wait than Fonti gives.</summary>
    WaitTooLong,
    Timeout,
    ConnectionFailed,

    /// <summary>The site answered with a status that is not a success.</summary>
    Refused,
}

/// <summary>A request that gave no result. The message holds no query string, which may carry a key.</summary>
public sealed class FetchException(FetchFailure failure, string message, int? status = null, Exception? cause = null)
    : FontiException(message, cause)
{
    public FetchFailure Failure { get; } = failure;

    /// <summary>The last status the site answered, if it answered.</summary>
    public int? Status { get; } = status;

    /// <summary>The site asked for a sign-in, rather than a payment or proof of being human.</summary>
    public bool NeedsSignIn { get; init; }

    /// <summary>Whether the same request may work a little later (L2-033).</summary>
    public bool IsTemporary => Failure switch
    {
        FetchFailure.Timeout or FetchFailure.ConnectionFailed => true,
        FetchFailure.Refused => Status is 408 or 429 or >= 500,
        _ => false,
    };
}
