using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api.Security;

/// <summary>
/// Adds the Content Security Policy to every response (L2-052): scripts, styles and connections from
/// this origin only, and no inline script. Angular adds its component styles in style elements, so
/// each page gets a nonce for them, which the page passes to Angular through ngCspNonce.
/// </summary>
public sealed class SecurityHeaders(RequestDelegate next)
{
    /// <summary>Where index.html takes the page's nonce. The e2e fixture puts one in the same way.</summary>
    public const string NoncePlaceholder = "FONTI_CSP_NONCE";

    public static string Policy(string nonce) =>
        $"default-src 'self'; script-src 'self'; style-src 'self' 'nonce-{nonce}'; connect-src 'self'; img-src 'self' data:; font-src 'self'; "
        + "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static string Nonce(HttpContext context) => (string)context.Items[nameof(Nonce)]!;

    public Task InvokeAsync(HttpContext context)
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        context.Items[nameof(Nonce)] = nonce;
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy = Policy(nonce);
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers.XFrameOptions = "DENY";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        return next(context);
    }
}
