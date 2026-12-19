using System.Security.Cryptography.X509Certificates;

namespace Fonti.Api;

/// <param name="Host">The loopback address it listens on, such as 127.0.0.1 (L2-051).</param>
/// <param name="Port">The port it listens on.</param>
/// <param name="Root">The folder of the built web interface, or null when it is not built.</param>
/// <param name="Version">Fonti's version, shown in the side rail.</param>
/// <param name="Logs">The folder of the day's log, named on the server error page.</param>
/// <param name="Home">The data folder, shown on the Settings and Profiles screens.</param>
/// <param name="Name">A name the hosts file points at this computer, such as www.fonti.com, or null (L2-085).</param>
/// <param name="NamePort">The port the owner types after the name, when something forwards it to <paramref name="Port"/>; otherwise null.</param>
/// <param name="SecurePort">The port it listens on with HTTPS for the name, or null when the name is answered with HTTP (L2-086).</param>
/// <param name="SecureNamePort">The HTTPS port in the address, when something forwards it to <paramref name="SecurePort"/>; otherwise null.</param>
/// <param name="Certificate">The certificate for the name, with its key, when <paramref name="SecurePort"/> is given.</param>
public sealed record WebOptions(
    string Host, int Port, string? Root, string Version, string Logs, string Home = "", string? Name = null, int? NamePort = null,
    int? SecurePort = null, int? SecureNamePort = null, X509Certificate2? Certificate = null)
{
    public const int DefaultPort = 4590;

    /// <summary>The port a browser uses when the address names none.</summary>
    public const int HttpPort = 80;

    /// <summary>The port a browser uses when an https address names none.</summary>
    public const int HttpsPort = 443;

    /// <summary>The address as the owner types it, such as 127.0.0.1:4590, or www.fonti.com.</summary>
    public string Address => Name is null ? Loopback
        : SecurePort is not null ? SecurePublicPort == HttpsPort ? Name : $"{Name}:{SecurePublicPort}"
        : PublicPort == HttpPort ? Name : $"{Name}:{PublicPort}";

    public Uri BaseAddress => new($"{(SecurePort is null ? "http" : "https")}://{Address}/");

    /// <summary>The HTTPS port in the address the owner types after the name.</summary>
    public int? SecurePublicPort => SecureNamePort ?? SecurePort;

    /// <summary>The port in the address the owner types after the name.</summary>
    public int PublicPort => NamePort ?? Port;

    /// <summary>
    /// What the server listens on: the chosen loopback address, or with a name both loopback
    /// addresses, because a name in the hosts file has an IPv4 and an IPv6 entry, and with HTTPS
    /// a second port for it.
    /// </summary>
    public string[] Listens => Name is null ? [$"http://{Loopback}"]
        : SecurePort is null ? [$"http://localhost:{Port}"]
        : [$"http://localhost:{Port}", $"https://localhost:{SecurePort}"];

    private string Loopback => $"{(Host.Contains(':') ? $"[{Host}]" : Host)}:{Port}";

    /// <summary>A path in the data folder as the owner reads it, with their home folder as ~, such as ~/.fonti/config.json.</summary>
    public string Shown(params string[] parts)
    {
        var path = Path.Combine([Home, .. parts]);
        var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return user.Length > 0 && path.StartsWith(user + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? "~" + path[user.Length..] : path;
    }
}
