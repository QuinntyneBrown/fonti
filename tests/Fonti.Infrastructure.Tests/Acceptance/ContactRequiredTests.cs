// Acceptance Test
// Traces to: L2-024
// Description: no request leaves Fonti until a contact is set, and every request then carries it
// in its User-Agent.

using Fonti.Application.Settings;
using Fonti.Infrastructure.Http;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class ContactRequiredTests
{
    [Fact]
    public async Task No_request_is_made_until_a_contact_is_set()
    {
        var site = new FakeSite();
        using var client = Client(site, new FontiSettings());

        var failure = await Assert.ThrowsAsync<ContactRequiredException>(() => client.GetAsync("https://library.example/events.rss"));

        Assert.Contains("fonti config set contact", failure.Message);
        Assert.Empty(site.UserAgents);
    }

    [Theory]
    [InlineData("you@example.com")]
    [InlineData("https://example.com/about?from=fonti")]
    public async Task Every_request_identifies_Fonti_and_the_contact(string contact)
    {
        var site = new FakeSite();
        using var client = Client(site, new FontiSettings { Contact = contact });

        await client.GetAsync("https://library.example/events.rss");

        Assert.Matches(@"^Fonti/\d+\.\d+ \(\+" + System.Text.RegularExpressions.Regex.Escape(contact) + @"\)$", Assert.Single(site.UserAgents));
    }

    [Fact]
    public async Task A_caller_cannot_replace_the_user_agent()
    {
        var site = new FakeSite();
        using var client = Client(site, new FontiSettings { Contact = "you@example.com" });
        var request = new HttpRequestMessage(HttpMethod.Get, "https://library.example/");
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0");

        await client.SendAsync(request);

        Assert.StartsWith("Fonti/", Assert.Single(site.UserAgents));
    }

    private static HttpClient Client(FakeSite site, FontiSettings settings) =>
        new(new IdentityHandler(new FixedSettings(settings)) { InnerHandler = site });

    private sealed class FixedSettings(FontiSettings settings) : ISettingsStore
    {
        public Task<FontiSettings> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(settings);

        public Task SaveAsync(FontiSettings changed, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakeSite : HttpMessageHandler
    {
        public List<string> UserAgents { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            UserAgents.Add(string.Join(' ', request.Headers.GetValues("User-Agent")));
            return Task.FromResult(new HttpResponseMessage());
        }
    }
}
