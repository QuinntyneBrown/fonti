using System.Globalization;
using Fonti.Application.Campaigns;
using Fonti.Domain.Campaigns;
using Microsoft.EntityFrameworkCore;

namespace Fonti.Infrastructure.Catalog;

/// <summary>Keeps campaigns and their checkpoints in the catalog.</summary>
public sealed class CatalogCampaignStore(IDbContextFactory<CatalogContext> catalogs) : ICampaignStore
{
    private const int Attempts = 5;

    public async Task<Campaign> AddAsync(Campaign campaign, CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        catalog.Campaigns.Add(campaign);
        await catalog.SaveChangesAsync(cancellationToken);
        return campaign;
    }

    public async Task<Campaign?> FindAsync(string id, CancellationToken cancellationToken)
    {
        if (NumberIn(id) is not { } number)
        {
            return null;
        }

        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.Campaigns.AsNoTracking().SingleOrDefaultAsync(c => c.Number == number, cancellationToken);
    }

    public async Task<Campaign?> ChangeAsync(string id, Action<Campaign> change, CancellationToken cancellationToken)
    {
        if (NumberIn(id) is not { } number)
        {
            return null;
        }

        for (var attempt = 1; ; attempt++)
        {
            await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
            if (await catalog.Campaigns.SingleOrDefaultAsync(c => c.Number == number, cancellationToken) is not { } campaign)
            {
                return null;
            }

            change(campaign);
            try
            {
                await catalog.SaveChangesAsync(cancellationToken);
                return campaign;
            }
            catch (DbUpdateConcurrencyException) when (attempt < Attempts)
            {
                // The runner and a stop changed it at once. Read it again.
            }
        }
    }

    public async Task<IReadOnlyList<Campaign>> ListAsync(CancellationToken cancellationToken)
    {
        await using var catalog = await catalogs.CreateDbContextAsync(cancellationToken);
        return await catalog.Campaigns.AsNoTracking().OrderByDescending(c => c.Number).ToListAsync(cancellationToken);
    }

    private static int? NumberIn(string id) =>
        id.StartsWith("cmp_", StringComparison.Ordinal) && int.TryParse(id.AsSpan(4), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
}
