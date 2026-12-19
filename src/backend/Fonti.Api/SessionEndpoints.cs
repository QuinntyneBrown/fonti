using Fonti.Api.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>Signing in with the one-time link, the session's details, and signing out (L2-052).</summary>
public static class SessionEndpoints
{
    public const string Path = "/api/session";

    public sealed record SignIn(string? Token);

    public sealed record SessionInfo(string Address, string Version);

    public static void Map(WebApplication app)
    {
        app.MapPost(Path, (SignIn body, WebSession sessions, HttpContext context) =>
        {
            if (sessions.SignIn(body.Token) is not { } signedIn)
            {
                return Results.Problem(statusCode: StatusCodes.Status410Gone, title: "This link was already used");
            }

            // HttpOnly keeps the session from scripts; the CSRF cookie is for this origin's script to send back.
            context.Response.Cookies.Append(WebSession.Cookie, signedIn.Session, Cookie(httpOnly: true, context.Request.IsHttps));
            context.Response.Cookies.Append(WebSession.XsrfCookie, signedIn.Xsrf, Cookie(httpOnly: false, context.Request.IsHttps));
            return Results.NoContent();
        });

        app.MapGet(Path, (WebOptions options) => new SessionInfo(options.Address, options.Version));

        app.MapDelete(Path, (WebSession sessions, HttpContext context) =>
        {
            sessions.SignOut(context.Request.Cookies[WebSession.Cookie]);
            context.Response.Cookies.Delete(WebSession.Cookie);
            context.Response.Cookies.Delete(WebSession.XsrfCookie);
            return Results.NoContent();
        });
    }

    private static CookieOptions Cookie(bool httpOnly, bool secure) => new()
    {
        HttpOnly = httpOnly,
        Secure = secure,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
    };
}
