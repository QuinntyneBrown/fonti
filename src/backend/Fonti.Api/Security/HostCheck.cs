using Fonti.Api.Pages;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api.Security;

/// <summary>
/// Refuses, with 403, a request whose Host is not a loopback name with the server's port, or the one
/// name fonti serve was given with its port (L2-085). A web page that points its own name at
/// 127.0.0.1 therefore cannot reach Fonti (DNS rebinding, L2-052).
/// </summary>
public sealed class HostCheck(RequestDelegate next, WebOptions options, AppPages pages)
{
    private static readonly HashSet<string> Loopback = new(["127.0.0.1", "localhost", "[::1]"], StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        // A browser leaves the port out of Host when it is 80.
        var host = context.Request.Host;
        var port = host.Port ?? WebOptions.HttpPort;
        if ((Loopback.Contains(host.Host) && port == options.Port)
            || (options.Name is not null && port == options.PublicPort && string.Equals(host.Host, options.Name, StringComparison.OrdinalIgnoreCase)))
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            await context.Response.WriteAsJsonAsync(new { title = "Fonti only answers on this computer.", status = 403 });
            return;
        }

        await pages.ForbiddenAsync(context);
    }
}
