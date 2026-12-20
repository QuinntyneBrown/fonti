using Fonti.Infrastructure.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Secrets;

/// <summary>
/// Masks every source's API key that is configured, before a command runs, so that a secret is masked even
/// where it arrives some other way, such as in an argument (L2-031).
/// </summary>
public sealed class KnownSecrets(IDbContextFactory<CatalogContext> catalogs, SecretResolver resolver)
{
    public async Task MaskAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var names = await catalog.Sources.Where(s => s.ApiKey != null).Select(s => s.ApiKey!).Distinct().ToListAsync(cancellationToken);
        foreach (var name in names)
        {
            resolver.TryResolve(name);
        }
    }
}
