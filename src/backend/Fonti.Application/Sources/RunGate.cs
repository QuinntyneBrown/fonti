using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Every job asks here whether its source may run, before any request (L2-010).</summary>
public static class RunGate
{
    /// <exception cref="InvalidInputException">The source may not run.</exception>
    public static void Check(Source source)
    {
        if (source.State != SourceState.Approved)
        {
            throw new InvalidInputException("Approve this source before running it.");
        }

        if (source.Terms == TermsVerdict.Forbids)
        {
            throw new InvalidInputException(Source.TermsForbidIt);
        }
    }
}
