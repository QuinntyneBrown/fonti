using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Reads terms of use for what they say about automated access.</summary>
public interface ITermsReader
{
    /// <returns>Null if there is any doubt, so that the owner decides (L2-048).</returns>
    Task<TermsReading?> ReadAsync(Uri url, CancellationToken cancellationToken);
}
