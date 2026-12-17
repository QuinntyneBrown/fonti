using System.Net;
using System.Net.Sockets;
using Fonti.Application.Fetching;

namespace Fonti.Infrastructure.Http;

/// <summary>Finds the addresses of a host.</summary>
public interface IHostResolver
{
    Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken);
}

/// <summary>Asks the computer's own DNS.</summary>
public sealed class DnsHostResolver : IHostResolver
{
    public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken) =>
        Dns.GetHostAddressesAsync(host, cancellationToken);
}

/// <summary>
/// Refuses any address that is not public http or https, so that no page can send Fonti to this
/// computer or the network it is on (L2-028).
/// </summary>
public sealed class AddressGuard(IHostResolver resolver)
{
    private static readonly IPNetwork[] NotPublic =
    [
        .. new[]
        {
            "0.0.0.0/8", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8", "169.254.0.0/16", "172.16.0.0/12", "192.0.0.0/24",
            "192.168.0.0/16", "198.18.0.0/15", "224.0.0.0/4", "240.0.0.0/4",
            "::/96", "64:ff9b::/96", "64:ff9b:1::/48", "2001::/32", "2002::/16", "fc00::/7", "fe80::/10", "fec0::/10", "ff00::/8",
        }.Select(IPNetwork.Parse),
    ];

    public async Task CheckAsync(Uri url, CancellationToken cancellationToken)
    {
        if (!url.IsAbsoluteUri || url.Scheme is not ("http" or "https"))
        {
            throw Refused();
        }

        await ResolveAsync(url.IdnHost, cancellationToken);
    }

    /// <summary>The host's addresses, if every one of them is public.</summary>
    public async Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken)
    {
        IPAddress[] addresses;
        try
        {
            addresses = IPAddress.TryParse(host, out var literal) ? [literal] : await resolver.ResolveAsync(host, cancellationToken);
        }
        catch (SocketException failure)
        {
            throw new FetchException(FetchFailure.ConnectionFailed, $"Could not find {host}.", cause: failure);
        }

        return addresses.Length > 0 && addresses.All(IsPublic) ? addresses : throw Refused();
    }

    public static bool IsPublic(IPAddress address)
    {
        var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return !NotPublic.Any(network => network.Contains(plain));
    }

    private static FetchException Refused() =>
        new(FetchFailure.AddressRefused, "Fonti reads only public http and https addresses.");
}
