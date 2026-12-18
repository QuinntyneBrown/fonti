using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Fonti.Api.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;

namespace Fonti.Api.Pages;

/// <summary>
/// Serves the built web interface. A path without an extension is one of its routes, so it gets
/// index.html, with the page's CSP nonce in place (L2-052).
/// </summary>
public sealed partial class AppPages(WebOptions options)
{
    private static readonly FileExtensionContentTypeProvider Types = new();

    private readonly string forbidden = ReadForbidden(options.Port);

    public async Task ServeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        if (options.Root is null || !File.Exists(Path.Combine(options.Root, "index.html")))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync("The web interface is not built. Run npm run build in src/frontend, then fonti serve again.");
            return;
        }

        if (!Path.HasExtension(path))
        {
            var index = await File.ReadAllTextAsync(Path.Combine(options.Root, "index.html"), context.RequestAborted);
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsync(index.Replace(SecurityHeaders.NoncePlaceholder, SecurityHeaders.Nonce(context), StringComparison.Ordinal));
            return;
        }

        var root = Path.GetFullPath(options.Root);
        var file = Path.GetFullPath(Path.Combine(root, path.TrimStart('/')));
        if (!file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(file))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = Types.TryGetContentType(file, out var type) ? type : "application/octet-stream";
        await context.Response.SendFileAsync(file, context.RequestAborted);
    }

    /// <summary>The page for a request with the wrong Host (L2-052). It is whole in itself: its own styles are allowed by their hash.</summary>
    public async Task ForbiddenAsync(HttpContext context)
    {
        var style = Style().Match(forbidden).Groups[1].Value;
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(style)));
        context.Response.Headers.ContentSecurityPolicy = $"default-src 'none'; style-src 'sha256-{hash}'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(forbidden);
    }

    private static string ReadForbidden(int port)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("forbidden.html")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Replace("FONTI_PORT", port.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [GeneratedRegex("<style>(.*?)</style>", RegexOptions.Singleline)]
    private static partial Regex Style();
}
