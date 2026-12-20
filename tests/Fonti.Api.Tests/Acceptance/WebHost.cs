using System.Net.Http.Json;
using Fonti.Adapters;
using Fonti.Agent;
using Fonti.Api;
using Fonti.Application;
using Fonti.Application.Fetching;
using Fonti.Infrastructure;
using Fonti.Testing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Fonti.Api.Tests.Acceptance;

/// <summary>Fonti's web interface on an in-memory server, with a built page that has a nonce placeholder.</summary>
internal sealed class WebHost : IAsyncDisposable
{
    public const string Origin = "http://127.0.0.1:4590";

    private readonly string root = Path.Combine(Path.GetTempPath(), $"fonti-web-{Guid.NewGuid():N}");
    private readonly WebApplication app;

    private WebHost(HttpMessageHandler? tutti)
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "index.html"), "<!doctype html><fn-root ngCspNonce=\"FONTI_CSP_NONCE\"></fn-root><script src=\"main.js\" type=\"module\"></script>");
        File.WriteAllText(Path.Combine(root, "main.js"), "console.log('Fonti');");
        app = FontiWeb.Build(new WebOptions("127.0.0.1", 4590, root, "0.1.0", "/home/owner/.fonti/logs", Path.Combine(root, "home")), services =>
        {
            services.AddFontiInfrastructure(name => name == "FONTI_HOME" ? Path.Combine(root, "home") : name == "TUTTI_TOKEN" && tutti != null ? "fake-token" : null)
                .AddFontiAgent()
                .AddFontiAdapters()
                .AddFontiApplication();
            if (tutti != null) services.AddSingleton(tutti);
            Catalog.Replace(services);
            services.Replace(ServiceDescriptor.Singleton<IPoliteHttpClient>(Sites));
            services.Replace(ServiceDescriptor.Singleton<ILanguageModel>(Model));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
            services.Replace(ServiceDescriptor.Singleton<Fonti.Application.Campaigns.ICampaignRunner>(Campaigns));
            services.AddSingleton<IHostLifetime, NoopLifetime>();
            services.AddSingleton<IServer>(provider => new TestServer(provider));
        });
    }

    public FakeCatalog Catalog { get; } = new();

    public MovableClock Clock { get; } = new();

    /// <summary>Every site a source reaches, answered from memory.</summary>
    public FakeSites Sites { get; } = new();

    public FakeLanguageModel Model { get; } = new();

    /// <summary>Records the campaigns fonti serve would run, and runs none, so that a test moves them itself.</summary>
    public FakeCampaignRunner Campaigns { get; } = new();

    public IServiceProvider Services => app.Services;

    /// <summary>The data folder, as FONTI_HOME names it.</summary>
    public string Home => Path.Combine(root, "home");

    public Fonti.Application.Runs.JobQueue Jobs => app.Services.GetRequiredService<Fonti.Application.Runs.JobQueue>();

    public AdapterGenerations Generations => app.Services.GetRequiredService<AdapterGenerations>();

    /// <summary>Stops the host as Ctrl+C on fonti serve does.</summary>
    public Task StopAsync() => app.StopAsync();

    public Fonti.Api.Security.WebSession Sessions => app.Services.GetRequiredService<Fonti.Api.Security.WebSession>();

    /// <param name="before">Seeds the catalog before the host starts, as a fonti.db left by an earlier fonti serve.</param>
    public static async Task<WebHost> StartAsync(Action<FakeCatalog>? before = null, HttpMessageHandler? tutti = null)
    {
        var host = new WebHost(tutti);
        before?.Invoke(host.Catalog);
        host.app.Services.GetRequiredService<Fonti.Infrastructure.DataFolders.DataFolder>().Create();
        await host.app.Services.GetRequiredService<Fonti.Infrastructure.Profiles.ProfileFiles>().InstallAsync(CancellationToken.None);
        await host.app.StartAsync();
        return host;
    }

    /// <summary>A browser on this computer, which keeps cookies, as a page from Fonti sends them.</summary>
    public Browser Browser(string host = "127.0.0.1:4590")
    {
        var server = (TestServer)app.Services.GetRequiredService<IServer>();
        var jar = new CookieJar(server.CreateHandler());
        return new Browser(new HttpClient(jar) { BaseAddress = new Uri($"http://{host}/") }, jar);
    }

    /// <summary>A connection to /api/hub, as fonti agent makes it, with the agent token and no cookie or Origin.</summary>
    public HubConnection AgentHub(string token) => Hub(new Dictionary<string, string>(), origin: null, agentToken: token);

    /// <summary>A connection to /api/hub over WebSockets, as a page makes it, with the cookies and the Origin given.</summary>
    public HubConnection Hub(IReadOnlyDictionary<string, string> cookies, string? origin = Origin, string address = "127.0.0.1:4590", string? agentToken = null)
    {
        var server = (TestServer)app.Services.GetRequiredService<IServer>();
        return new HubConnectionBuilder()
            .WithUrl($"http://{address}/api/hub", options =>
            {
                options.SkipNegotiation = true;
                options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.WebSockets;
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var client = server.CreateWebSocketClient();
                    client.ConfigureRequest = request =>
                    {
                        request.Headers.Host = address;
                        if (cookies.Count > 0)
                        {
                            request.Headers.Cookie = string.Join("; ", cookies.Select(c => $"{c.Key}={c.Value}"));
                        }

                        if (origin is not null)
                        {
                            request.Headers.Origin = origin;
                        }

                        if (agentToken is not null)
                        {
                            request.Headers["X-Fonti-Agent"] = agentToken;
                        }
                    };
                    return await client.ConnectAsync(context.Uri, cancellationToken);
                };
            })
            .AddJsonProtocol(json => json.PayloadSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
            .Build();
    }

    /// <summary>Opens the sign-in link, as the page does, and returns the CSRF token it was given.</summary>
    public async Task<string> SignInAsync(Browser browser)
    {
        using var response = await browser.Http.SendAsync(Post("/api/session", new { token = Sessions.SignInToken }));
        response.EnsureSuccessStatusCode();
        return browser.Jar.Cookies["fonti-xsrf"];
    }

    public static HttpRequestMessage Post(string path, object? body, string? origin = Origin, HttpMethod? method = null)
    {
        var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = body is null ? null : JsonContent.Create(body) };
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        return request;
    }

    public async ValueTask DisposeAsync()
    {
        await app.StopAsync();
        await app.DisposeAsync();
        Directory.Delete(root, recursive: true);
    }

    private sealed class NoopLifetime : IHostLifetime
    {
        public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

internal sealed record Browser(HttpClient Http, CookieJar Jar) : IDisposable
{
    public void Dispose() => Http.Dispose();
}

/// <summary>Keeps the cookies a response sets and sends them back, as a browser does.</summary>
internal sealed class CookieJar(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    public Dictionary<string, string> Cookies { get; } = [];

    public List<string> SetCookies { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Cookies.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", Cookies.Select(c => $"{c.Key}={c.Value}")));
        }

        var response = await base.SendAsync(request, cancellationToken);
        foreach (var header in response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [])
        {
            SetCookies.Add(header);
            var pair = header.Split(';')[0].Split('=', 2);
            if (pair[1].Length == 0)
            {
                Cookies.Remove(pair[0]);
            }
            else
            {
                Cookies[pair[0]] = pair[1];
            }
        }

        return response;
    }
}
