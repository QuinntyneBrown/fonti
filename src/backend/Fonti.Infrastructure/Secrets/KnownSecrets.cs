using Fonti.Application.Settings;
using Fonti.Domain.Secrets;
using Fonti.Infrastructure.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Secrets;

/// <summary>
/// Masks every secret that is configured, before a command runs, so that a secret is masked even
/// where it arrives some other way, such as in an argument (L2-031).
/// </summary>
public sealed class KnownSecrets(ISettingsStore settings, IDbContextFactory<CatalogContext> catalogs, SecretResolver resolver)
{
    public async Task MaskAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        var names = await catalog.Sources.Where(s => s.ApiKey != null).Select(s => s.ApiKey!).Distinct().ToListAsync(cancellationToken);
        foreach (var name in names.Append(await ModelKeyAsync(cancellationToken)))
        {
            resolver.TryResolve(name);
        }
    }

    private async Task<SecretRef> ModelKeyAsync(CancellationToken cancellationToken)
    {
        try
        {
            return new SecretRef((await settings.LoadAsync(cancellationToken)).ModelKeyEnv);
        }
        catch (Application.FontiException)
        {
            // A damaged config.json is reported by the commands that need it.
            return new SecretRef(new FontiSettings().ModelKeyEnv);
        }
    }
}
