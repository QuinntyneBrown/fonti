using Fonti.Application.Dashboard;
using Microsoft.AspNetCore.Builder;

namespace Fonti.Api;

/// <summary>The dashboard (L2-053). What changes reaches open pages through the hub (L2-057, L2-091).</summary>
public static class LiveEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/dashboard", (DashboardHandler dashboard, CancellationToken cancellationToken) => dashboard.HandleAsync(cancellationToken));
    }
}
