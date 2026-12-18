using Fonti.Api.Pages;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api.Security;

/// <summary>
/// Refuses, with 403, a request whose Host is not a loopback name with the server's port. A web page
/// that points its own name at 127.0.0.1 therefore cannot reach Fonti (DNS rebinding, L2-052).
/// </summary>
public sealed class HostCheck(RequestDelegate next, WebOptions options, AppPages pages)
{
    private readonly HashSet<string> accepted = new(
        new[] { "127.0.0.1", "localhost", "[::1]" }.Select(name => $"{name}:{options.Port}"), StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        if (accepted.Contains(context.Request.Host.Value ?? ""))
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
