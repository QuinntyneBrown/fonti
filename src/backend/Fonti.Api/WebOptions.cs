namespace Fonti.Api;

/// <param name="Host">The loopback address it listens on, such as 127.0.0.1 (L2-051).</param>
/// <param name="Port">The port it listens on.</param>
/// <param name="Root">The folder of the built web interface, or null when it is not built.</param>
/// <param name="Version">Fonti's version, shown in the side rail.</param>
/// <param name="Logs">The folder of the day's log, named on the server error page.</param>
public sealed record WebOptions(string Host, int Port, string? Root, string Version, string Logs)
{
    public const int DefaultPort = 4590;

    /// <summary>The address as the owner types it, such as 127.0.0.1:4590.</summary>
    public string Address => $"{(Host.Contains(':') ? $"[{Host}]" : Host)}:{Port}";

    public Uri BaseAddress => new($"http://{Address}/");
}
