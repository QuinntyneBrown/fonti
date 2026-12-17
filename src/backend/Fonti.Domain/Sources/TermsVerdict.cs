namespace Fonti.Domain.Sources;

/// <summary>What a source's terms of use say about automated access (L2-025).</summary>
public enum TermsVerdict
{
    Allows,
    Silent,
    Forbids,
}

public static class TermsVerdicts
{
    /// <summary>The verdict in words that follow "Its terms".</summary>
    public static string Words(this TermsVerdict verdict) => verdict switch
    {
        TermsVerdict.Allows => "allow automated access",
        TermsVerdict.Silent => "say nothing about automated access",
        _ => "forbid automated access",
    };
}
