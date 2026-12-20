using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.TestHost;

namespace Fonti.Cli.Tests.Acceptance;

/// <summary>
/// The server fonti serve starts, in memory. It records the addresses it was told to listen on, and
/// can fail as a busy port does.
/// </summary>
internal sealed class FakeWebServer : IServer
{
    private readonly ServerAddressesFeature addresses = new();
    private TestServer? inner;

    public FakeWebServer() => Features.Set<IServerAddressesFeature>(addresses);

    public IFeatureCollection Features { get; } = new FeatureCollection();

    /// <summary>When set, starting fails as Kestrel does when another program has the port.</summary>
    public bool PortInUse { get; set; }

    /// <summary>Done when fonti serve is listening.</summary>
    public TaskCompletionSource Started { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Waits for the next start rather than one before.</summary>
    public Task NextStart()
    {
        Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return Started.Task;
    }

    public IReadOnlyList<string> Addresses => [.. addresses.Addresses];

    /// <summary>The server for one run of fonti serve, given that run's services.</summary>
    public IServer For(IServiceProvider services)
    {
        inner?.Dispose();
        inner = new TestServer(services);
        addresses.Addresses.Clear();
        return this;
    }

    /// <summary>A browser on this computer, pointed at the address fonti serve listens on.</summary>
    public HttpClient Client()
    {
        var client = inner!.CreateClient();
        client.BaseAddress = new Uri(Addresses[0]);
        return client;
    }

    public async Task StartAsync<TContext>(IHttpApplication<TContext> application, CancellationToken cancellationToken)
        where TContext : notnull
    {
        if (PortInUse)
        {
            throw new IOException($"Failed to bind to address {Addresses[0]}: address already in use.", new AddressInUseException("Address already in use"));
        }

        await ((IServer)inner!).StartAsync(application, cancellationToken);
        Started.TrySetResult();
    }

    public Task StopAsync(CancellationToken cancellationToken) => ((IServer)inner!).StopAsync(cancellationToken);

    public void Dispose() => inner?.Dispose();
}

/// <summary>Records the links fonti serve opens, instead of opening a browser.</summary>
internal sealed class FakeBrowser : IBrowser
{
    public List<Uri> Opened { get; } = [];

    private readonly TaskCompletionSource<Uri> firstLink = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<Uri> FirstLink => firstLink.Task;

    public void Open(Uri link)
    {
        Opened.Add(link);
        firstLink.TrySetResult(link);
    }
}
