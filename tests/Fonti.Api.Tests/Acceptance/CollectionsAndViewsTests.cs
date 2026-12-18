// Acceptance Test
// Traces to: L2-068, L2-069, L2-070, L2-071
// Description: collections are named, hold sources in the owner's order and never change them;
// saved views keep an address under a name; built-in views count their sources.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fonti.Domain.Sources;

namespace Fonti.Api.Tests.Acceptance;

public sealed class CollectionsAndViewsTests : IAsyncLifetime
{
    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
        using var catalog = host.Catalog.CreateDbContext();
        catalog.AddRange(
            new Source("Brampton Library", new Uri("https://brampton.example/events.rss"), SourceType.Rss),
            new Source("Caledon Library", new Uri("https://caledon.example/events.rss"), SourceType.Rss),
            new Source("Mississauga Library", new Uri("https://mississauga.example/events.rss"), SourceType.Rss));
        catalog.SaveChanges();
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task A_collection_lists_its_sources_in_the_owners_order()
    {
        var (created, collection) = await SendAsync(HttpMethod.Post, "/api/collections", new { name = "Peel libraries" });
        var id = collection.GetProperty("id").GetString();
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0003", "src_0001" }, action = "collect", value = id });
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0002" }, action = "collect", value = id });

        Assert.Equal(HttpStatusCode.Created, created);
        Assert.Equal(["Mississauga Library", "Brampton Library", "Caledon Library"], Names(await GetAsync($"/api/sources?collection={id}")));

        // The page shows Mississauga and Caledon, say after a search, and the owner swaps them: Brampton keeps its place.
        await SendAsync(HttpMethod.Post, $"/api/collections/{id}/order", new { ids = new[] { "src_0002", "src_0003" } });

        Assert.Equal(["Caledon Library", "Brampton Library", "Mississauga Library"], Names(await GetAsync($"/api/sources?collection={id}")));
        var listed = Assert.Single((await GetAsync("/api/collections")).EnumerateArray());
        Assert.Equal(3, listed.GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task A_name_already_used_is_refused()
    {
        await SendAsync(HttpMethod.Post, "/api/collections", new { name = "Peel libraries" });

        var (status, problem) = await SendAsync(HttpMethod.Post, "/api/collections", new { name = " Peel libraries " });
        var (blank, _) = await SendAsync(HttpMethod.Post, "/api/collections", new { name = " " });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("There is already a collection called Peel libraries.", problem.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, blank);
    }

    [Fact]
    public async Task Deleting_or_renaming_a_collection_never_changes_its_sources()
    {
        var (_, collection) = await SendAsync(HttpMethod.Post, "/api/collections", new { name = "To fix" });
        var id = collection.GetProperty("id").GetString();
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "collect", value = id });

        var (renamed, _) = await SendAsync(HttpMethod.Put, $"/api/collections/{id}", new { name = "To fix this weekend" });
        var (deleted, _) = await SendAsync(HttpMethod.Delete, $"/api/collections/{id}", null);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NoContent), (renamed, deleted));
        Assert.Empty((await GetAsync("/api/collections")).EnumerateArray());
        Assert.Equal(3, (await GetAsync("/api/sources")).GetProperty("matching").GetInt32());
    }

    [Fact]
    public async Task Removing_sources_from_a_collection_can_be_undone()
    {
        var (_, collection) = await SendAsync(HttpMethod.Post, "/api/collections", new { name = "Peel libraries" });
        var id = collection.GetProperty("id").GetString();
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001", "src_0002" }, action = "collect", value = id });

        var (_, removed) = await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "uncollect", value = id });
        await SendAsync(HttpMethod.Post, "/api/sources/undo", removed.GetProperty("undo"));

        Assert.Equal(2, (await GetAsync($"/api/sources?collection={id}")).GetProperty("matching").GetInt32());
    }

    [Fact]
    public async Task A_saved_view_keeps_its_address_and_the_built_in_views_count_their_sources()
    {
        await SendAsync(HttpMethod.Post, "/api/sources/bulk", new { ids = new[] { "src_0001" }, action = "favourite" });

        var (created, view) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Libraries by score", query = "search=library&sort=-score" });
        var (duplicate, problem) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Libraries by score", query = "" });
        var (builtIn, _) = await SendAsync(HttpMethod.Delete, "/api/views/favourites", null);

        Assert.Equal(HttpStatusCode.Created, created);
        Assert.Equal("search=library&sort=-score", view.GetProperty("query").GetString());
        Assert.Equal("There is already a view called Libraries by score.", problem.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, duplicate);
        Assert.Equal(HttpStatusCode.BadRequest, builtIn);

        var views = (await GetAsync("/api/views")).EnumerateArray().ToList();
        Assert.Equal(
            ["Favourites", "Needs troubleshooting", "Failing", "Awaiting review", "Private", "Awaiting a visibility decision", "Libraries by score"],
            views.Select(v => v.GetProperty("name").GetString()));
        Assert.Equal(1, views[0].GetProperty("count").GetInt32());
        Assert.True(views[0].GetProperty("builtIn").GetBoolean());
    }

    [Fact]
    public async Task Views_can_be_renamed_reordered_and_deleted()
    {
        var (_, first) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "First", query = "tab=review" });
        var (_, second) = await SendAsync(HttpMethod.Post, "/api/views", new { name = "Second", query = "tab=approved" });

        await SendAsync(HttpMethod.Post, "/api/views/order", new { ids = new[] { second.GetProperty("id").GetString(), first.GetProperty("id").GetString() } });
        await SendAsync(HttpMethod.Put, $"/api/views/{first.GetProperty("id").GetString()}", new { name = "Awaiting my review", query = "tab=review&sort=name" });

        var mine = (await GetAsync("/api/views")).EnumerateArray().Where(v => !v.GetProperty("builtIn").GetBoolean()).ToList();
        Assert.Equal(["Second", "Awaiting my review"], mine.Select(v => v.GetProperty("name").GetString()));
        Assert.Equal("tab=review&sort=name", mine[1].GetProperty("query").GetString());

        var (deleted, _) = await SendAsync(HttpMethod.Delete, $"/api/views/{second.GetProperty("id").GetString()}", null);
        Assert.Equal(HttpStatusCode.NoContent, deleted);
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, object? body)
    {
        using var request = WebHost.Post(path, body ?? new { }, method: method);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static List<string?> Names(JsonElement page) => [.. page.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("name").GetString())];
}
