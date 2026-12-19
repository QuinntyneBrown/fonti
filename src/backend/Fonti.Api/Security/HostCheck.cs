using Fonti.Api.Pages;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api.Security;

/// <summary>
/// Refuses, with 403, a request whose Host is not a loopback name with the server's port, or the one
/// name fonti serve was given with its port (L2-085). A web page that points its own name at
/// 127.0.0.1 therefore cannot reach Fonti (DNS rebinding, L2-052). When the name is served with
/// HTTPS, a request for it over HTTP is sent to the HTTPS address (L2-086).
/// </summary>
public sealed class HostCheck(RequestDelegate next, WebOptions options, AppPages pages)
{
    private static readonly HashSet<string> Loopback = new(["127.0.0.1", "localhost", "[::1]"], StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        // A browser leaves the port out of Host when it is the scheme's own: 80, or 443 with HTTPS.
        var host = context.Request.Host;
        var https = context.Request.IsHttps;
        var port = host.Port ?? (https ? WebOptions.HttpsPort : WebOptions.HttpPort);
        var named = options.Name is not null && string.Equals(host.Host, options.Name, StringComparison.OrdinalIgnoreCase);
        var plainName = named && !https && port == options.PublicPort;
        if ((!https && Loopback.Contains(host.Host) && port == options.Port)
            || (plainName && options.SecurePort is null)
            || (named && https && port == options.SecurePublicPort))
        {
            await next(context);
            return;
        }

        if (plainName)
        {
            // Not a permanent redirect: a browser would keep it after Fonti is removed.
            context.Response.StatusCode = StatusCodes.Status307TemporaryRedirect;
            context.Response.Headers.Location = new Uri(options.BaseAddress, $"{context.Request.Path.Value?.TrimStart('/')}{context.Request.QueryString}").AbsoluteUri;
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
