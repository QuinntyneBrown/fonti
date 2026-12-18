// Acceptance Test
// Traces to: L2-081, L2-079, L2-052
// Description: GET /api/tagged takes the search as a typed query: it answers the design's example
// with its two sources and its failed job, titles a campaign by its profile, and refuses a query
// it cannot read with status 400, what is wrong and where. The language itself is tested without
// a host, in Fonti.Infrastructure.Tests.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Testing;

namespace Fonti.Api.Tests.Acceptance;

public sealed class TagQueryApiTests : IAsyncLifetime
{
    private WebHost host = null!;
    private Browser browser = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        await host.SignInAsync(browser);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task A_query_finds_records_and_one_that_cannot_be_read_is_refused_with_its_position()
    {
        DesignCatalog.Seed(host.Catalog, host.Clock.GetUtcNow());
        const string example = """tags has all ("Prenatal", "Toronto") and (kind = source or status = failed)""";
        using var stranger = host.Browser();

        var found = await GetAsync($"/api/tagged?query={Uri.EscapeDataString(example)}");
        var withoutSources = await GetAsync($"/api/tagged?query={Uri.EscapeDataString(example)}&kinds=job,campaign");
        var campaigns = await GetAsync($"/api/tagged?query={Uri.EscapeDataString("""title ~ "EARLY years" and not tags has "Online" """)}&has=tag_0099");
        var everything = await GetAsync("/api/tagged?query=");
        using var refused = await browser.Http.GetAsync($"/api/tagged?query={Uri.EscapeDataString("""tags has all ("Prenatal", "Toronot") and not""")}");
        var why = await refused.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal((2, 1, 0, 3), Counts(found));
        Assert.Equal(["src_0002", "src_0001", "run_0002"], Ids(found));
        Assert.Equal((2, 1, 0, 1), Counts(withoutSources));
        Assert.Equal(["run_0002"], Ids(withoutSources));
        // A campaign is titled by its profile's name, and with a query the tags of the pills are not read.
        Assert.Equal((0, 0, 2, 2), Counts(campaigns));
        Assert.Equal(["cmp_0003", "cmp_0001"], Ids(campaigns));
        Assert.Equal((7, 4, 3, 14), Counts(everything));
        Assert.Equal((HttpStatusCode.BadRequest, "No tag called “Toronot”", 27),
            (refused.StatusCode, why.GetProperty("title").GetString(), why.GetProperty("position").GetInt32()));
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.Http.GetAsync("/api/tagged?query=kind%20%3D%20job")).StatusCode);
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private static (int Sources, int Jobs, int Campaigns, int Matching) Counts(JsonElement page) =>
        (page.GetProperty("sources").GetInt32(), page.GetProperty("jobs").GetInt32(), page.GetProperty("campaigns").GetInt32(), page.GetProperty("matching").GetInt32());

    private static List<string?> Ids(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("id").GetString())];
}
