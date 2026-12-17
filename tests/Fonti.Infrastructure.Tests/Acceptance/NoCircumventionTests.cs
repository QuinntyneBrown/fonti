// Acceptance Test
// Traces to: L2-026
// Description: a sign-in page, a paywall or a bot check ends the request with one message and is
// never tried another way, and requests carry no cookies and use no proxy.

using System.Net;
using Fonti.Application.Fetching;
using Fonti.Infrastructure.Http;
using Fonti.Infrastructure.Tests.Fakes;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class NoCircumventionTests
{
    private const string Page = "https://library.example/events";

    private readonly FakeWeb web = new(new FakeClock());

    [Theory]
    [InlineData(401, "", true)]
    [InlineData(402, "")]
    [InlineData(403, "<title>Just a moment...</title><div id='challenge-platform'></div>")]
    [InlineData(503, "<title>Just a moment...</title>")]
    [InlineData(429, "<div class='g-recaptcha'></div>")]
    [InlineData(200, "<html><head><title>Attention Required! | Cloudflare</title></head></html>")]
    [InlineData(200, "<html><title>Sign in - City Portal</title><form><input name=p type=\"password\"></form></html>", true)]
    [InlineData(200, "<html><script type='application/ld+json'>{\"isAccessibleForFree\": false}</script></html>")]
    public async Task A_sign_in_a_paywall_or_a_bot_check_ends_the_request(int status, string body, bool needsSignIn = false)
    {
        web.Answers(Page, () => FakeWeb.Page(body, status: (HttpStatusCode)status));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch());

        Assert.Equal("The source asked for a sign-in or a bot check", failure.Message);
        Assert.Equal((FetchFailure.Challenged, needsSignIn), (failure.Failure, failure.NeedsSignIn));
        Assert.Single(web.PageVisits);
    }

    [Fact]
    public async Task A_redirect_to_a_sign_in_page_ends_the_request()
    {
        web.Answers(Page, () => FakeWeb.Redirect("/account/login?returnUrl=/events"))
            .Answers("https://library.example/account/login?returnUrl=/events", () => FakeWeb.Page("<form></form>"));

        var failure = await Assert.ThrowsAsync<FetchException>(() => Fetch());

        Assert.Equal((FetchFailure.Challenged, true), (failure.Failure, failure.NeedsSignIn));
        Assert.Single(web.PageVisits);
    }

    [Theory]
    [InlineData("<title>Events</title><form><input type='password'></form>")]
    [InlineData("<title>Contact us</title><div class='g-recaptcha'></div>")]
    [InlineData("<title>How to sign in to your library account</title><p>Workshop</p>")]
    public async Task An_ordinary_page_with_a_login_box_or_a_form_check_is_read(string body)
    {
        web.Answers(Page, () => FakeWeb.Page(body));

        await Fetch();

        Assert.Single(web.PageVisits);
    }

    [Fact]
    public void Connections_keep_no_cookies_use_no_proxy_and_follow_no_redirect_unchecked()
    {
        using var handler = HttpTransport.CreateHandler(new AddressGuard(web));

        Assert.False(handler.UseCookies);
        Assert.False(handler.UseProxy);
        Assert.False(handler.AllowAutoRedirect);
    }

    [Theory]
    [InlineData("Cookie")]
    [InlineData("user-agent")]
    public void A_caller_cannot_send_a_cookie_or_another_user_agent(string header) =>
        Assert.Throws<ArgumentException>(() =>
            new FetchRequest(new Uri(Page)) { Headers = new Dictionary<string, string> { [header] = "x" } });

    private async Task Fetch()
    {
        await using var result = await web.Client().FetchAsync(new FetchRequest(new Uri(Page)), default);
    }
}
