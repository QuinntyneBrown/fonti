namespace Fonti.Domain.Sources;

/// <summary>Finds the one form shared by all the ways to write an address that reach the same data (L2-007).</summary>
public static class UrlNormalizer
{
    public static string Canonicalize(Uri url)
    {
        // Uri has already put the scheme and host in lowercase and dropped a default port.
        var host = url.IdnHost.StartsWith("www.", StringComparison.Ordinal) ? url.IdnHost[4..] : url.IdnHost;
        var port = url.IsDefaultPort ? string.Empty : $":{url.Port}";
        var parameters = url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !IsTracking(p.Split('=')[0]))
            .Order(StringComparer.Ordinal)
            .ToList();
        var query = parameters.Count == 0 ? string.Empty : $"?{string.Join('&', parameters)}";
        return $"{url.Scheme}://{host}{port}{url.AbsolutePath.TrimEnd('/')}{query}";
    }

    private static bool IsTracking(string name) =>
        name.StartsWith("utm_", StringComparison.OrdinalIgnoreCase)
        || name.Equals("fbclid", StringComparison.OrdinalIgnoreCase)
        || name.Equals("gclid", StringComparison.OrdinalIgnoreCase);
}
