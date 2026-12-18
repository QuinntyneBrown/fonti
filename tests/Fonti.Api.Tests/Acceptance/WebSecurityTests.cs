// Acceptance Test
// Traces to: L2-052, L2-027
// Description: the web interface signs a browser in once with the link fonti serve prints, refuses
// other host names, refuses changes without a CSRF token from this origin, and sends a Content
// Security Policy with no inline script.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fonti.Api.Tests.Acceptance;

public sealed class WebSecurityTests : IAsyncLifetime
{
    private WebHost host = null!;

    public async Task InitializeAsync() => host = await WebHost.StartAsync();

    public async Task DisposeAsync() => await host.DisposeAsync();

    [Fact]
    public async Task The_sign_in_link_gives_an_HttpOnly_SameSite_Strict_session_and_works_once()
    {
        using var browser = host.Browser();
        var token = host.Sessions.SignInToken;

        using var first = await browser.Http.SendAsync(WebHost.Post("/api/session", new { token }));
        using var second = await host.Browser().Http.SendAsync(WebHost.Post("/api/session", new { token }));

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        var session = Assert.Single(browser.Jar.SetCookies, c => c.StartsWith("fonti-session=", StringComparison.Ordinal));
        Assert.Contains("httponly", session, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", session, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Gone, second.StatusCode);
        Assert.Equal("This link was already used", (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_wrong_token_does_not_sign_in_and_does_not_use_up_the_link()
    {
        using var browser = host.Browser();

        using var wrong = await browser.Http.SendAsync(WebHost.Post("/api/session", new { token = "guessed" }));

        Assert.Equal(HttpStatusCode.Gone, wrong.StatusCode);
        Assert.DoesNotContain("fonti-session", browser.Jar.Cookies.Keys);
        await host.SignInAsync(browser);
    }

    [Fact]
    public async Task The_API_answers_401_without_the_session_and_200_with_it()
    {
        using var browser = host.Browser();
        using var before = await browser.Http.GetAsync("/api/session");
        await host.SignInAsync(browser);

        var session = await browser.Http.GetFromJsonAsync<JsonElement>("/api/session");

        Assert.Equal(HttpStatusCode.Unauthorized, before.StatusCode);
        Assert.Equal(("127.0.0.1:4590", "0.1.0"), (session.GetProperty("address").GetString(), session.GetProperty("version").GetString()));
    }

    [Theory]
    [InlineData("evil.example")]
    [InlineData("evil.example:4590")]
    [InlineData("127.0.0.1:4591")]
    [InlineData("localhost")]
    public async Task A_request_for_another_host_name_gets_403(string name)
    {
        using var browser = host.Browser(name);

        using var page = await browser.Http.GetAsync("/");
        using var api = await browser.Http.GetAsync("/api/session");

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (page.StatusCode, api.StatusCode));
        Assert.Contains("Fonti only answers on this computer", await page.Content.ReadAsStringAsync());
        Assert.DoesNotContain("<script", await page.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("localhost:4590")]
    [InlineData("[::1]:4590")]
    public async Task Loopback_names_with_the_port_are_answered(string name)
    {
        using var browser = host.Browser(name);

        using var page = await browser.Http.GetAsync("/sources");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Fact]
    public async Task A_change_without_a_CSRF_token_gets_403()
    {
        using var browser = host.Browser();
        await host.SignInAsync(browser);

        using var response = await browser.Http.SendAsync(WebHost.Post("/api/session", null, method: HttpMethod.Delete));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.Http.GetAsync("/api/session")).StatusCode);
    }

    [Theory]
    [InlineData("http://evil.example")]
    [InlineData("http://127.0.0.1:3000")]
    [InlineData(null)]
    public async Task A_change_from_another_origin_gets_403_even_with_the_token(string? origin)
    {
        using var browser = host.Browser();
        var xsrf = await host.SignInAsync(browser);
        var request = WebHost.Post("/api/session", null, origin, HttpMethod.Delete);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);

        using var response = await browser.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_change_with_the_token_from_this_origin_is_made()
    {
        using var browser = host.Browser();
        var xsrf = await host.SignInAsync(browser);
        var request = WebHost.Post("/api/session", null, method: HttpMethod.Delete);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);

        using var response = await browser.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.Http.GetAsync("/api/session")).StatusCode);
    }

    [Fact]
    public async Task A_change_with_another_method_gets_403()
    {
        using var browser = host.Browser();
        var xsrf = await host.SignInAsync(browser);
        var request = WebHost.Post("/api/session", new { }, method: HttpMethod.Patch);
        request.Headers.Add("X-Fonti-Xsrf", xsrf);

        using var response = await browser.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Pages_allow_scripts_styles_and_connections_only_from_this_origin_with_no_inline_script()
    {
        using var browser = host.Browser();

        using var page = await browser.Http.GetAsync("/campaigns/cmp_0001");
        var html = await page.Content.ReadAsStringAsync();

        var policy = page.Headers.GetValues("Content-Security-Policy").Single();
        var nonce = System.Text.RegularExpressions.Regex.Match(html, "ngCspNonce=\"([^\"]+)\"").Groups[1].Value;
        Assert.Contains("script-src 'self';", policy);
        Assert.Contains("connect-src 'self';", policy);
        Assert.Contains($"style-src 'self' 'nonce-{nonce}';", policy);
        Assert.DoesNotContain("unsafe", policy);
        Assert.NotEqual("FONTI_CSP_NONCE", nonce);
        Assert.NotEqual(nonce, System.Text.RegularExpressions.Regex.Match(await browser.Http.GetStringAsync("/"), "ngCspNonce=\"([^\"]+)\"").Groups[1].Value);
    }

    [Fact]
    public async Task Built_files_are_served_and_nothing_outside_the_build_is()
    {
        using var browser = host.Browser();

        using var script = await browser.Http.GetAsync("/main.js");
        using var outside = await browser.Http.GetAsync("/..%2F..%2Fetc%2Fpasswd.txt");

        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Equal("text/javascript", script.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, outside.StatusCode);
    }
}
