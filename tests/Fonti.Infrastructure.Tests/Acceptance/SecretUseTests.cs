// Acceptance Test
// Traces to: L2-031
// Description: a secret is read from the environment or user secrets at the moment of use and
// masked from then on, and a recorded fixture keeps no credentials.

using Fonti.Application;
using Fonti.Application.Secrets;
using Fonti.Domain.Secrets;
using Fonti.Infrastructure.Secrets;

namespace Fonti.Infrastructure.Tests.Acceptance;

public class SecretUseTests
{
    private readonly SecretMasker masker = new();

    [Fact]
    public void A_secret_in_the_environment_is_masked_once_it_is_used()
    {
        var resolver = new SecretResolver(name => name == "OPEN_DATA_KEY" ? "not-a-real-key" : null, masker);

        Assert.Equal("not-a-real-key", resolver.Resolve(new SecretRef("OPEN_DATA_KEY")));
        Assert.Equal("X-Api-Key: ***", masker.Mask("X-Api-Key: not-a-real-key"));
    }

    [Fact]
    public void A_secret_can_be_kept_in_user_secrets()
    {
        var home = Directory.CreateTempSubdirectory("fonti-test-").FullName;
        try
        {
            var resolver = new SecretResolver(name => name is "HOME" or "APPDATA" ? home : null, masker);
            Directory.CreateDirectory(Path.GetDirectoryName(resolver.UserSecretsFile)!);
            File.WriteAllText(resolver.UserSecretsFile, "{ \"OPEN_DATA_KEY\": \"from-user-secrets\" }");

            Assert.Equal("from-user-secrets", resolver.Resolve(new SecretRef("OPEN_DATA_KEY")));
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }
    }

    [Fact]
    public void A_secret_that_is_not_set_is_named_in_the_error()
    {
        var failure = Assert.Throws<SetupException>(() => new SecretResolver(_ => null, masker).Resolve(new SecretRef("OPEN_DATA_KEY")));

        Assert.Contains("OPEN_DATA_KEY", failure.Message);
    }

    [Fact]
    public void A_fixture_keeps_no_credentials_in_its_headers()
    {
        masker.Register("not-a-real-key");
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = "Bearer abc", ["cookie"] = "a=b", ["Set-Cookie"] = "s=1", ["X-Api-Key"] = "abc",
            ["Ocp-Apim-Subscription-Key"] = "abc", ["X-Auth-Token"] = "abc",
            ["Content-Type"] = "application/json", ["ETag"] = "\"1\"", ["Link"] = "<https://a.example/?page=2&api_key=abc>; rel=\"next\"",
            ["X-Echo"] = "not-a-real-key",
        };

        var kept = new FixtureScrubber(masker).Headers(headers);

        Assert.Equal(["Content-Type", "ETag", "Link", "X-Echo"], kept.Keys.Order());
        Assert.Equal("<https://a.example/?page=2>; rel=\"next\"", kept["Link"]);
        Assert.Equal("***", kept["X-Echo"]);
    }

    [Theory]
    [InlineData("https://a.example/events?api_key=abc&page=2", "https://a.example/events?page=2")]
    [InlineData("https://a.example/events?page=2&KEY=abc", "https://a.example/events?page=2")]
    [InlineData("https://a.example/events?access_token=abc", "https://a.example/events")]
    [InlineData("https://a.example/events?q=not-a-real-key", "https://a.example/events?q=***")]
    [InlineData("https://a.example/events?keyword=baby&city=Toronto", "https://a.example/events?keyword=baby&city=Toronto")]
    public void A_fixture_keeps_no_key_in_its_address(string url, string expected)
    {
        masker.Register("not-a-real-key");

        Assert.Equal(expected, new FixtureScrubber(masker).Url(new Uri(url)));
    }

    [Theory]
    [InlineData("<link>https://a.example/e?id=1&amp;api_key=abc</link>", "<link>https://a.example/e?id=1</link>")]
    [InlineData("<link>https://a.example/e?token=abc&amp;id=1</link>", "<link>https://a.example/e?id=1</link>")]
    [InlineData("<link>https://a.example/e?id=1&amp;key=abc&amp;page=2</link>", "<link>https://a.example/e?id=1&amp;page=2</link>")]
    public void A_fixture_keeps_no_key_in_addresses_written_in_markup(string text, string expected) =>
        Assert.Equal(expected, new FixtureScrubber(masker).Text(text));
}
