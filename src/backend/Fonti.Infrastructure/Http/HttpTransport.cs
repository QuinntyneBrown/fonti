using System.Net.Sockets;

namespace Fonti.Infrastructure.Http;

/// <summary>What carries a request once every rule has allowed it.</summary>
public sealed class HttpTransport(HttpMessageHandler handler) : HttpMessageInvoker(handler)
{
    /// <summary>
    /// Connections that keep no cookies, use no proxy and follow no redirect. The address is
    /// checked again as the connection is made, because a name can resolve differently by then.
    /// </summary>
    public static SocketsHttpHandler CreateHandler(AddressGuard guard) => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        AutomaticDecompression = System.Net.DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        ConnectCallback = async (context, cancellationToken) =>
        {
            var addresses = await guard.ResolveAsync(context.DnsEndPoint.Host, cancellationToken);
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
    };
}
