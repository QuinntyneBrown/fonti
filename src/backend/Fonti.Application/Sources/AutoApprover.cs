using Fonti.Application.Adapters;
using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Approves a new candidate if it passes every rule of its profile, or records why it waits (L2-048).</summary>
public sealed class AutoApprover(ITermsReader terms, ISourceStore sources, IAdapters adapters, TimeProvider clock)
{
    /// <returns>The source as it was saved.</returns>
    public async Task<Source> ReviewAsync(Source candidate, Profile profile, CancellationToken cancellationToken)
    {
        // Reading terms costs a request and tokens, so it waits until nothing else stands in the way.
        var reading = candidate is { Terms: null, TermsUrl: { } url } && AutoApprovalPolicy.Evaluate(candidate, profile, clock.GetUtcNow()).OnlyTermsMatter
            ? await terms.ReadAsync(url, cancellationToken)
            : null;
        return await sources.ChangeAsync(candidate.Id, source =>
        {
            if (reading is not null)
            {
                source.RecordTerms(reading);
            }

            var now = clock.GetUtcNow();
            source.ReviewByRule(AutoApprovalPolicy.Evaluate(source, profile, now), now);
            if (source.State == SourceState.Approved)
            {
                source.UseAdapter(adapters.For(source)?.Id);
            }
        }, cancellationToken) ?? candidate;
    }
}
