// Acceptance Test
// Traces to: L2-038, L2-048
// Description: the Profiles screen lists every profile file, a broken one with its problems and
// their JSON paths, and a profile's page turns automatic approval on or off without changing
// anything else in the file.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fonti.Api.Tests.Acceptance;

public sealed class ProfilesTests : IAsyncLifetime
{
    private const string Gta = "gta-pregnancy-early-years";

    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    private string GtaFile => Path.Combine(host.Home, "profiles", $"{Gta}.json");

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync();
        browser = host.Browser();
        xsrf = await host.SignInAsync(browser);
    }

    public async Task DisposeAsync()
    {
        browser.Dispose();
        await host.DisposeAsync();
    }

    [Fact]
    public async Task The_Profiles_screen_lists_each_profile_with_its_scope_and_sources()
    {
        var list = await GetAsync("/api/profiles");

        Assert.EndsWith("profiles", list.GetProperty("folder").GetString());
        var gta = list.GetProperty("profiles").EnumerateArray().Single();
        Assert.Equal(Gta, gta.GetProperty("id").GetString());
        Assert.Equal($"profiles/{Gta}.json", gta.GetProperty("file").GetString());
        Assert.Equal("Pregnancy and the early years in the GTA", gta.GetProperty("name").GetString());
        Assert.True(gta.GetProperty("autoApprove").GetBoolean());
        Assert.Equal(25, gta.GetProperty("municipalities").GetInt32());
        Assert.Equal(0, gta.GetProperty("problems").GetInt32());
        Assert.Equal(JsonValueKind.Null, gta.GetProperty("lastCampaign").ValueKind);
    }

    [Fact]
    public async Task A_broken_profile_shows_its_problems_with_JSON_paths_and_hides_no_other()
    {
        await File.WriteAllTextAsync(Path.Combine(host.Home, "profiles", "broken.json"), """{ "id": "broken", "name": "Broken" }""");

        var list = await GetAsync("/api/profiles");
        var broken = await GetAsync("/api/profiles/broken");
        using var campaigns = await browser.Http.GetAsync("/api/campaigns");

        Assert.Equal([ "broken", Gta ], list.GetProperty("profiles").EnumerateArray().Select(p => p.GetProperty("id").GetString()));
        Assert.True(list.GetProperty("profiles")[0].GetProperty("problems").GetInt32() > 0);
        Assert.Equal(JsonValueKind.Null, broken.GetProperty("profile").ValueKind);
        Assert.NotEmpty(broken.GetProperty("problems").EnumerateArray());
        Assert.All(broken.GetProperty("problems").EnumerateArray(), p => Assert.StartsWith("$", p.GetString()));
        Assert.Equal(HttpStatusCode.OK, campaigns.StatusCode);
    }

    [Fact]
    public async Task Turning_automatic_approval_off_saves_it_and_changes_nothing_else_in_the_file()
    {
        var before = await File.ReadAllTextAsync(GtaFile);

        var (status, profile) = await PostAsync($"/api/profiles/{Gta}/auto-approve", new { isOn = false });
        var after = await File.ReadAllTextAsync(GtaFile);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(profile.GetProperty("profile").GetProperty("autoApprove").GetBoolean());
        Assert.Equal(before.Replace("\"autoApprove\": true", "\"autoApprove\": false", StringComparison.Ordinal), after);
    }

    [Fact]
    public async Task A_missing_profile_answers_not_found()
    {
        using var response = await browser.Http.GetAsync("/api/profiles/nothing-here");
        var (status, _) = await PostAsync("/api/profiles/nothing-here/auto-approve", new { isOn = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(string path, object body)
    {
        using var request = WebHost.Post(path, body);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private async Task<JsonElement> GetAsync(string path) => await browser.Http.GetFromJsonAsync<JsonElement>(path);
}
