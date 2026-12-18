// Acceptance Test
// Traces to: L2-057, L2-063
// Description: /api/stream tells an open page within one second when a job, source or campaign
// changes, whichever process changed it, and says "stopping" when fonti serve stops.

using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class LiveStreamTests : IAsyncLifetime
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private WebHost host = null!;
    private Browser browser = null!;
    private StreamReader stream = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        await host.SignInAsync(browser);
        var response = await browser.Http.GetAsync("/api/stream", HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        stream = new StreamReader(await response.Content.ReadAsStreamAsync());
        Assert.Equal(": connected", await stream.ReadLineAsync().WaitAsync(Patience));
        await stream.ReadLineAsync();
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task A_job_that_starts_is_sent_within_one_second()
    {
        Add(new Run(RunKind.Job, "src_0001", null, host.Clock.GetUtcNow()));
        host.Clock.Advance(LiveEndpoints.Every);

        Assert.Equal(["event: job", "data: {}"], await NextAsync());
    }

    [Fact]
    public async Task A_source_that_changes_is_sent()
    {
        Add(new Source("Library", new Uri("https://library.example/events.rss"), SourceType.Rss));
        host.Clock.Advance(LiveEndpoints.Every);

        Assert.Equal(["event: source", "data: {}"], await NextAsync());
    }

    [Fact]
    public async Task A_mark_the_owner_sets_elsewhere_is_sent()
    {
        Add(new Source("Library", new Uri("https://library.example/events.rss"), SourceType.Rss));
        host.Clock.Advance(LiveEndpoints.Every);
        Assert.Equal(["event: source", "data: {}"], await NextAsync());

        using (var catalog = host.Catalog.CreateDbContext())
        {
            catalog.Sources.Single().MarkFavourite(true);
            catalog.SaveChanges();
        }

        host.Clock.Advance(LiveEndpoints.Every);
        Assert.Equal(["event: source", "data: {}"], await NextAsync());
    }

    [Fact]
    public async Task Nothing_is_sent_while_nothing_changes()
    {
        host.Clock.Advance(LiveEndpoints.Every);
        host.Clock.Advance(LiveEndpoints.Every);
        Add(new Run(RunKind.Job, "src_0001", null, host.Clock.GetUtcNow()));
        host.Clock.Advance(LiveEndpoints.Every);

        Assert.Equal(["event: job", "data: {}"], await NextAsync());
    }

    [Fact]
    public async Task Stopping_fonti_serve_says_so_and_ends_the_stream()
    {
        var stopping = host.StopAsync();

        Assert.Equal(["event: stopping", "data: {}"], await NextAsync());
        Assert.Null(await stream.ReadLineAsync().WaitAsync(Patience));
        await stopping.WaitAsync(Patience);
    }

    private void Add(object entity)
    {
        using var catalog = host.Catalog.CreateDbContext();
        catalog.Add(entity);
        catalog.SaveChanges();
    }

    private async Task<string[]> NextAsync()
    {
        var kind = await stream.ReadLineAsync().WaitAsync(Patience);
        var data = await stream.ReadLineAsync().WaitAsync(Patience);
        Assert.Equal("", await stream.ReadLineAsync().WaitAsync(Patience));
        return [kind!, data!];
    }
}
