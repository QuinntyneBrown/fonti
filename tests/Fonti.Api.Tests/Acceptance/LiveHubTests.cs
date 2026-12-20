// Acceptance Test
// Traces to: L2-057, L2-063, L2-091, L2-052
// Description: /api/hub tells a signed-in page within one second when a job, source or campaign
// changes, whichever process changed it, tells it each agent job's status, and says "stopping" when
// fonti serve stops. A page that is not signed in, or comes from another origin or host, is refused.

using System.Threading.Channels;
using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class LiveHubTests : IAsyncLifetime
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly Channel<string> heard = Channel.CreateUnbounded<string>();
    private WebHost host = null!;
    private Browser browser = null!;
    private HubConnection hub = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        await host.SignInAsync(browser);
        hub = host.Hub(browser.Jar.Cookies);
        hub.On<string>("changed", kind => heard.Writer.TryWrite(kind));
        hub.On("stopping", () => heard.Writer.TryWrite("stopping"));
        hub.On<AgentJobView>("job", job => heard.Writer.TryWrite($"job {job.Id} {job.Status}"));
        await hub.StartAsync().WaitAsync(Patience);

        // StartAsync completes at the handshake. Wait for a round trip after the page has
        // joined its group before changing the catalog or stopping the server. A page
        // cannot claim work, so this also checks its permissions without creating a job.
        await Assert.ThrowsAsync<HubException>(() => hub.InvokeAsync("ClaimNext").WaitAsync(Patience));
    }

    public async Task DisposeAsync()
    {
        await hub.DisposeAsync();
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task A_job_that_starts_is_sent_within_one_second()
    {
        Add(new Run(RunKind.Job, "src_0001", null, host.Clock.GetUtcNow()));
        host.Clock.Advance(Live.LiveChanges.Every);

        Assert.Equal("job", await NextAsync());
    }

    [Fact]
    public async Task A_source_that_changes_is_sent()
    {
        Add(new Source("Library", new Uri("https://library.example/events.rss"), SourceType.Rss));
        host.Clock.Advance(Live.LiveChanges.Every);

        Assert.Equal("source", await NextAsync());
    }

    [Fact]
    public async Task A_mark_the_owner_sets_elsewhere_is_sent()
    {
        Add(new Source("Library", new Uri("https://library.example/events.rss"), SourceType.Rss));
        host.Clock.Advance(Live.LiveChanges.Every);
        Assert.Equal("source", await NextAsync());

        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.Sources.Single().MarkFavourite(true);
            catalog.SaveChanges();
        }

        host.Clock.Advance(Live.LiveChanges.Every);
        Assert.Equal("source", await NextAsync());
    }

    [Fact]
    public async Task Nothing_is_sent_while_nothing_changes()
    {
        host.Clock.Advance(Live.LiveChanges.Every);
        host.Clock.Advance(Live.LiveChanges.Every);
        Add(new Run(RunKind.Job, "src_0001", null, host.Clock.GetUtcNow()));
        host.Clock.Advance(Live.LiveChanges.Every);

        Assert.Equal("job", await NextAsync());
    }

    [Fact]
    public async Task Each_agent_job_is_sent_as_it_is_queued_starts_and_ends()
    {
        var queue = host.Services.GetRequiredService<AgentQueue>();

        var job = await queue.EnqueueAsync(new AgentRequest(AgentJobKind.Ask, "Judge", "{}", "{}", AgentTools.None), CancellationToken.None);
        await queue.ClaimNextAsync(CancellationToken.None);
        await queue.FailAsync(job.Id, "Claude Code is not installed", CancellationToken.None);

        Assert.Equal("job agent_0001 Queued", await NextAsync());
        Assert.Equal("job agent_0001 Running", await NextAsync());
        Assert.Equal("job agent_0001 Failed", await NextAsync());
    }

    [Fact]
    public async Task Stopping_fonti_serve_says_so_and_closes_the_connection()
    {
        var closed = new TaskCompletionSource();
        hub.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };

        var stopping = host.StopAsync();

        Assert.Equal("stopping", await NextAsync());
        await closed.Task.WaitAsync(Patience);
        await stopping.WaitAsync(Patience);
    }

    [Theory]
    [InlineData(false, WebHost.Origin, "127.0.0.1:4590")]
    [InlineData(true, "http://evil.example", "127.0.0.1:4590")]
    [InlineData(true, null, "127.0.0.1:4590")]
    [InlineData(true, "http://evil.example:4590", "evil.example:4590")]
    public async Task A_page_that_is_not_signed_in_or_not_from_fonti_is_refused(bool signedIn, string? origin, string address)
    {
        await using var other = host.Hub(signedIn ? browser.Jar.Cookies : new Dictionary<string, string>(), origin, address);

        await Assert.ThrowsAnyAsync<Exception>(() => other.StartAsync().WaitAsync(Patience));
    }

    [Fact]
    public async Task A_page_may_open_the_hub_with_CONNECT_as_browsers_do_over_HTTP_2_and_nothing_else_with_it()
    {
        using var hubRequest = new HttpRequestMessage(HttpMethod.Connect, "/api/hub");
        hubRequest.Headers.Add("Origin", WebHost.Origin);
        using var otherRequest = new HttpRequestMessage(HttpMethod.Connect, "/api/sources");
        otherRequest.Headers.Add("Origin", WebHost.Origin);

        using var hubAnswer = await browser.Http.SendAsync(hubRequest);
        using var otherAnswer = await browser.Http.SendAsync(otherRequest);

        Assert.NotEqual(System.Net.HttpStatusCode.Forbidden, hubAnswer.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, otherAnswer.StatusCode);
    }

    private void Add(object entity)
    {
        using var catalog = host.Catalog.CreateDbContext();
        catalog.Add(entity);
        catalog.SaveChanges();
    }

    private async Task<string> NextAsync() => await heard.Reader.ReadAsync().AsTask().WaitAsync(Patience);
}
