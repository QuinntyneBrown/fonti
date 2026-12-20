using Microsoft.AspNetCore.Http;

namespace Fonti.Api.Security;

/// <summary>
/// The rules every request to the API meets (L2-052): a session cookie, and for a change a POST, PUT
/// or DELETE from this origin with the session's CSRF token. The built pages hold no data, so the
/// browser may load them to show the sign-in page.
/// </summary>
public sealed class RequestGuard(RequestDelegate next, WebSession sessions, AgentToken agentToken)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        // This endpoint authenticates raw bytes with a per-job signature.
        if (context.GetEndpoint()?.Metadata.GetMetadata<TuttiCallback>() != null)
        {
            await next(context);
            return;
        }

        // fonti agent opens the hub with its token, and no cookie or Origin: it is not a page (L2-094).
        if (request.Path.StartsWithSegments(Live.FontiHub.Path) && request.Headers.ContainsKey(AgentToken.Header))
        {
            if (!agentToken.Accepts(request.Headers[AgentToken.Header]))
            {
                await RefuseAsync(context, StatusCodes.Status401Unauthorized, "The agent token is wrong. fonti agent reads it from the data folder.");
                return;
            }

            context.Items[Live.FontiHub.AgentItem] = true;
            await next(context);
            return;
        }

        // Over HTTP/2 a browser opens the hub's WebSocket with CONNECT rather than GET (RFC 8441). It reads, like GET.
        var opensHub = HttpMethods.IsConnect(request.Method) && request.Path.StartsWithSegments(Live.FontiHub.Path);
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method) || opensHub;
        if (!safe && Refusal(context) is { } why)
        {
            await RefuseAsync(context, StatusCodes.Status403Forbidden, why);
            return;
        }

        if (request.Path.StartsWithSegments("/api") && !SignsIn(request) && !sessions.IsSignedIn(request.Cookies[WebSession.Cookie]))
        {
            await RefuseAsync(context, StatusCodes.Status401Unauthorized, "Open the link that fonti serve printed to sign in.");
            return;
        }

        // A WebSocket is not bound by the browser's same-origin rules, so the hub checks the page's origin itself (L2-091).
        if (request.Path.StartsWithSegments(Live.FontiHub.Path) && !FromThisOrigin(request))
        {
            await RefuseAsync(context, StatusCodes.Status403Forbidden, "The request did not come from a Fonti page.");
            return;
        }

        await next(context);
    }

    private string? Refusal(HttpContext context)
    {
        var request = context.Request;
        if (!(HttpMethods.IsPost(request.Method) || HttpMethods.IsPut(request.Method) || HttpMethods.IsDelete(request.Method)))
        {
            return "Fonti changes things only with POST, PUT or DELETE.";
        }

        if (!FromThisOrigin(request))
        {
            return "The request did not come from a Fonti page.";
        }

        // The one-time token in the sign-in link does the CSRF token's work: the page has no session yet.
        if (!SignsIn(request) && !sessions.Accepts(request.Cookies[WebSession.Cookie], request.Headers[WebSession.XsrfHeader]))
        {
            return "The request has no valid CSRF token. Reload the page.";
        }

        return null;
    }

    private static bool FromThisOrigin(HttpRequest request) =>
        string.Equals(request.Headers.Origin, $"{request.Scheme}://{request.Host.Value}", StringComparison.OrdinalIgnoreCase);

    private static bool SignsIn(HttpRequest request) => HttpMethods.IsPost(request.Method) && request.Path == SessionEndpoints.Path;

    private static Task RefuseAsync(HttpContext context, int status, string title)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new { title, status });
    }
}
