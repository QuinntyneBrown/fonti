using Fonti.Application.Adapters;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Every job asks here whether its source may run, before any request (L2-010).</summary>
public static class RunGate
{
    public const string TestFirst = "Record a fixture and test this adapter first.";

    /// <summary>Whether a job may run the source against the live site.</summary>
    /// <exception cref="InvalidInputException">The source may not run.</exception>
    public static void Check(Source source, IAdapters adapters)
    {
        CheckApproved(source);
        AdapterOf(source, adapters);
        if (source.AdapterTestedAt is null)
        {
            throw new InvalidInputException(TestFirst);
        }
    }

    /// <summary>Whether any request may be made to the source.</summary>
    /// <exception cref="InvalidInputException">The source may not be read.</exception>
    public static void CheckApproved(Source source)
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

    /// <exception cref="InvalidInputException">No adapter fits the source.</exception>
    /// <exception cref="InvalidInputException">The source's mapping lacks a field the adapter needs (L2-012).</exception>
    public static AdapterInfo AdapterOf(Source source, IAdapters adapters)
    {
        var adapter = adapters.For(source) ?? throw new InvalidInputException("No adapter fits this source yet.");
        var missing = adapter.RequiredConfig.Where(field => !source.Mapping.ContainsKey(field)).ToList();
        return missing.Count == 0
            ? adapter
            : throw new InvalidInputException(
                $"This source's mapping needs {Words.List(missing)}. Add it with: fonti source {source.Id} --map {missing[0]}=<value>");
    }
}
