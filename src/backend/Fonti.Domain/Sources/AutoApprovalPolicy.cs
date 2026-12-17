using Fonti.Domain.Profiles;

namespace Fonti.Domain.Sources;

/// <summary>The rules a candidate must pass to be approved without the owner (L2-048).</summary>
public static class AutoApprovalPolicy
{
    public static ApprovalDecision Evaluate(Source source, Profile profile, DateTimeOffset now)
    {
        var access = source.Access == SourceAccess.Open;
        var robots = source.RobotsVerdict?.StartsWith(Source.RobotsAllow, StringComparison.Ordinal) ?? false;
        var terms = source.Terms is TermsVerdict.Allows or TermsVerdict.Silent;
        var waitsForTerms = source is { Terms: null, TermsUrl: not null };
        var sample = source.Sample.Any(item => item.Fits == true && item.Start > now && !IsExcluded(item, profile));
        return new ApprovalDecision(
        [
            new(access, access ? "It is open to everyone" : "It needs an API key or a sign-in"),
            new(robots, robots ? "robots.txt allows it" : "robots.txt does not say that it is allowed"),
            new(terms, source.Terms is { } verdict ? $"Its terms {verdict.Words()}"
                : source.TermsUrl is null ? "No terms of use were found" : "What its terms allow is unclear", IsOnTerms: true),
            new(sample, sample ? "It has a coming event in the area and in scope" : "No coming event in the area and in scope was seen"),
        ], access && robots && sample, waitsForTerms);
    }

    private static bool IsExcluded(SampleItem item, Profile profile) =>
        profile.ExcludedPhrases.Any(phrase => item.Title.Contains(phrase, StringComparison.OrdinalIgnoreCase));
}

/// <param name="Rules">Every rule, in order.</param>
/// <param name="OnlyTermsMatter">Whether every rule except the one on terms is passed.</param>
/// <param name="WaitsForTerms">Whether there are terms with no verdict.</param>
public sealed record ApprovalDecision(IReadOnlyList<RuleResult> Rules, bool OnlyTermsMatter, bool WaitsForTerms)
{
    public bool Approves => Rules.All(rule => rule.Passed);

    /// <summary>Why it is not approved. Terms are read last, so if another rule fails nothing is said of terms that nobody read.</summary>
    public string Failures => string.Join(". ", Rules.Where(rule => !rule.Passed && (OnlyTermsMatter || !WaitsForTerms || !rule.IsOnTerms)).Select(rule => rule.Words));
}

/// <param name="Words">Why it passed or failed, as the owner reads it.</param>
public sealed record RuleResult(bool Passed, string Words, bool IsOnTerms = false);
