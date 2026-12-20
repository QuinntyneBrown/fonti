// Acceptance Test
// Traces to: L2-061, L2-024, L2-046
// Description: the Settings screen reads config.json, saves every value by the rules of
// fonti config set or saves nothing, and keeps the settings it does not show.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fonti.Api.Tests.Acceptance;

public sealed class SettingsTests : IAsyncLifetime
{
    private WebHost host = null!;
    private Browser browser = null!;
    private string xsrf = null!;

    private string Config => Path.Combine(host.Home, "config.json");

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
    public async Task At_first_run_there_is_no_contact_and_the_defaults_show()
    {
        var settings = await browser.Http.GetFromJsonAsync<JsonElement>("/api/settings");

        Assert.Equal(JsonValueKind.Null, settings.GetProperty("contact").ValueKind);
        Assert.Equal(1, settings.GetProperty("delaySeconds").GetDouble());
        Assert.Equal(20_000, settings.GetProperty("maxRequestsPerDay").GetInt32());
        Assert.Equal("claude-sonnet-5-5", settings.GetProperty("model").GetString());
        Assert.False(settings.TryGetProperty("modelKeyEnv", out _));
        Assert.Equal("Fonti/0.1", settings.GetProperty("userAgent").GetString());
        Assert.EndsWith("config.json", settings.GetProperty("file").GetString());
        Assert.Equal("127.0.0.1:4590", settings.GetProperty("address").GetString());
    }

    [Fact]
    public async Task Values_that_break_a_rule_are_each_named_and_nothing_is_saved()
    {
        var (status, problem) = await SaveAsync(contact: "quinn", delay: "0.5");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("2 things to fix", problem.GetProperty("title").GetString());
        var errors = problem.GetProperty("errors");
        Assert.Equal("Enter an email address or a web address, like you@example.com or https://example.com.", errors.GetProperty("contact").GetString());
        Assert.Equal("Enter at least 1 second.", errors.GetProperty("delay").GetString());
        Assert.False(File.Exists(Config));
    }

    [Fact]
    public async Task Saving_keeps_the_settings_the_screen_does_not_show_and_drops_the_old_model_key_name()
    {
        // From before Fonti asked the Claude Code agent: the name of the key's variable is ignored (L2-096).
        await File.WriteAllTextAsync(Config, """{ "modelKeyEnv": "FONTI_MODEL_KEY", "targets": [] }""");

        var (status, saved) = await SaveAsync(contact: "you@example.com", delay: "1.5", requests: "500", tokens: "1000");
        var json = JsonDocument.Parse(await File.ReadAllTextAsync(Config)).RootElement;

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("you@example.com", saved.GetProperty("contact").GetString());
        Assert.Equal(1.5, json.GetProperty("delaySeconds").GetDouble());
        Assert.Equal(500, json.GetProperty("maxRequestsPerDay").GetInt32());
        Assert.Equal(1000, json.GetProperty("maxTokensPerDay").GetInt32());
        Assert.False(json.TryGetProperty("modelKeyEnv", out _));
        Assert.Equal(JsonValueKind.Array, json.GetProperty("targets").ValueKind);
    }

    [Fact]
    public async Task Settings_that_cannot_be_read_name_the_file_and_leave_it_as_it_is()
    {
        await File.WriteAllTextAsync(Config, "{ not json");

        using var response = await browser.Http.GetAsync("/api/settings");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("config.json", problem.GetProperty("title").GetString());
        Assert.Equal("{ not json", await File.ReadAllTextAsync(Config));
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> SaveAsync(
        string contact, string delay, string requests = "20000", string tokens = "2000000", string model = "claude-sonnet-5-5")
    {
        using var request = WebHost.Post("/api/settings", new
        {
            contact, delaySeconds = delay, maxRequestsPerDay = requests, model, maxTokensPerDay = tokens,
        });
        request.Headers.Add("X-Fonti-Xsrf", xsrf);
        using var response = await browser.Http.SendAsync(request);
        return (response.StatusCode, JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone());
    }
}
