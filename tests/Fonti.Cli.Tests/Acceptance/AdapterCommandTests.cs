// Acceptance Test
// Traces to: L2-011, L2-012, L2-014, L2-029, L2-031
// Description: an approved feed gets the feed adapter. The owner records a fixture from one live
// request and tests the adapter against it without the network, and only then can the source run.

using System.Runtime.CompilerServices;
using System.Text.Json;
using Fonti.Adapters;
using Fonti.Application.Adapters;
using Fonti.Application.Fetching;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class AdapterCommandTests : IDisposable
{
    private const string Feed = "https://library.example/events.rss";
    private const string TestFirst = "Record a fixture and test this adapter first.";

    private readonly TemporaryHome home = new();

    private string Fixture => Path.Combine(home.Path, "adapters", "src_0001", "fixture.json");

    public void Dispose() => home.Dispose();

    [Theory]
    [InlineData(SourceType.Rss)]
    [InlineData(SourceType.Atom)]
    public void An_approved_feed_gets_the_feed_adapter(SourceType type)
    {
        Approve(type);

        Assert.Equal("feed", Source().GetProperty("adapter").GetString());
    }

    [Fact]
    public void A_web_page_gets_no_adapter_and_cannot_be_recorded_or_run()
    {
        Approve(SourceType.Html);

        Assert.Equal(JsonValueKind.Null, Source().GetProperty("adapter").ValueKind);
        Refused("No adapter fits this source yet.", "adapter", "record", "src_0001");
        Refused("No adapter fits this source yet.", "adapter", "test", "src_0001");
        Refused("No adapter fits this source yet.", "run", "src_0001");
        Assert.Empty(home.Sites.Visits);
    }

    [Fact]
    public void Recording_saves_a_fixture_from_one_live_request_with_the_items_it_holds()
    {
        Approve();

        var result = CliRunner.Run(home, "adapter", "record", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Recorded 2 items", result.Output);
        Assert.Contains("Baby time", result.Output);
        Assert.Contains(Fixture, result.Output);
        Assert.Equal([Feed], home.Sites.Visits);
        var saved = JsonDocument.Parse(File.ReadAllText(Fixture)).RootElement;
        Assert.Equal(Feed, saved.GetProperty("url").GetString());
        Assert.Equal(home.Clock.GetUtcNow(), saved.GetProperty("recordedAt").GetDateTimeOffset());
        Assert.Equal(["one", "two"], saved.GetProperty("expected").EnumerateArray().Select(i => i.GetProperty("key").GetString()));
    }

    [Fact]
    public void Recording_again_keeps_the_previous_fixture_as_a_backup()
    {
        Approve();
        CliRunner.Run(home, "adapter", "record", "src_0001");
        var first = File.ReadAllText(Fixture);
        home.Sites.Has(Feed, Rss("<item><guid>three</guid><title>New</title></item>"));

        CliRunner.Run(home, "adapter", "record", "src_0001");

        Assert.Equal(first, File.ReadAllText(Path.Combine(Path.GetDirectoryName(Fixture)!, "fixture.previous.json")));
        Assert.Contains("three", File.ReadAllText(Fixture));
    }

    [Fact]
    public void A_fixture_holds_no_credentials()
    {
        Approve(body: Rss("<item><guid>one</guid><title>Baby time</title><link>https://library.example/e?id=1&amp;api_key=hidden</link></item>"));

        CliRunner.Run(home, "adapter", "record", "src_0001");

        Assert.DoesNotContain("hidden", File.ReadAllText(Fixture));
        Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
    }

    [Fact]
    public void A_response_without_items_is_not_kept_as_a_fixture()
    {
        Approve(body: Rss(""));

        var result = CliRunner.Run(home, "adapter", "record", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("found no items", result.Error);
        Assert.False(File.Exists(Fixture));
    }

    [Fact]
    public void Testing_runs_the_adapter_on_its_fixture_without_the_network()
    {
        Approve();
        CliRunner.Run(home, "adapter", "record", "src_0001");
        home.Sites.Visits.Clear();

        var result = CliRunner.Run(home, "adapter", "test", "src_0001");

        Assert.Equal((0, "Passed. The adapter found all 2 expected items."), (result.ExitCode, result.Output.Trim()));
        Assert.Empty(home.Sites.Visits);
        Assert.Equal(home.Clock.GetUtcNow(), Source().GetProperty("adapterTestedAt").GetDateTimeOffset());
    }

    [Fact]
    public void A_test_fails_when_the_items_are_not_the_expected_ones()
    {
        Approve();
        CliRunner.Run(home, "adapter", "record", "src_0001");
        File.WriteAllText(Fixture, File.ReadAllText(Fixture).Replace("\"key\": \"two\"", "\"key\": \"2\"").Replace("\"title\": \"Baby time\"", "\"title\": \"Toddler time\""));

        var result = CliRunner.Run(home, "adapter", "test", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Failed.", result.Output);
        Assert.Contains("one: title is \"Baby time\", but \"Toddler time\" was expected.", result.Output);
        Assert.Contains("2 was expected, but not found.", result.Output);
        Assert.Contains("two was found, but not expected.", result.Output);
        Refused(TestFirst, "run", "src_0001");
    }

    [Fact]
    public void An_adapter_that_makes_its_own_request_fails_its_test()
    {
        Approve();
        CliRunner.Run(home, "adapter", "record", "src_0001");
        home.Adapters.Add(new SneakyAdapter());

        var result = CliRunner.Run(home, "adapter", "test", "src_0001");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("It made a request without the client it was given.", result.Output);
    }

    [Fact]
    public void An_adapter_that_asks_for_another_address_fails_its_test()
    {
        Approve();
        CliRunner.Run(home, "adapter", "record", "src_0001");
        home.Adapters.Add(new LostAdapter());

        Assert.Contains("https://library.example/other", CliRunner.Run(home, "adapter", "test", "src_0001").Output);
    }

    [Fact]
    public void A_test_needs_a_fixture()
    {
        Approve();

        Refused("Record a fixture first", "adapter", "test", "src_0001");
    }

    [Fact]
    public void A_source_does_not_run_before_its_adapter_has_a_fixture_and_passed()
    {
        Approve();
        Refused(TestFirst, "run", "src_0001");

        CliRunner.Run(home, "adapter", "record", "src_0001");
        home.Sites.Visits.Clear();
        Refused(TestFirst, "run", "src_0001");
        Assert.Empty(home.Sites.Visits);

        CliRunner.Run(home, "adapter", "test", "src_0001");
        Assert.DoesNotContain(TestFirst, CliRunner.Run(home, "run", "src_0001").Error);

        CliRunner.Run(home, "adapter", "record", "src_0001");
        Refused(TestFirst, "run", "src_0001");
    }

    [Fact]
    public void A_source_that_is_not_approved_is_not_recorded()
    {
        Propose(SourceType.Rss);

        Refused("Approve this source before running it.", "adapter", "record", "src_0001");
        Assert.Empty(home.Sites.Visits);
    }

    [Fact]
    public void The_owner_can_raise_how_much_is_read_from_a_source()
    {
        Approve();
        CliRunner.Run(home, "adapter", "record", "src_0001");

        Assert.Equal(0, CliRunner.Run(home, "source", "src_0001", "--max-size", "200").ExitCode);
        CliRunner.Run(home, "adapter", "record", "src_0001");

        Assert.Equal([50L << 20, 200L << 20], home.Sites.Requests.Select(r => r.MaxBytes));
        Assert.Equal(200, Source().GetProperty("maxSize").GetInt32());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1025")]
    public void A_size_outside_the_limits_is_refused(string size)
    {
        Approve();

        Refused("from 1 to 1024", "source", "src_0001", "--max-size", size);
    }

    [Theory]
    [InlineData("record")]
    [InlineData("test")]
    public void An_ID_that_does_not_exist_is_refused(string command) => Refused("No source with that ID.", "adapter", command, "src_0099");

    private void Refused(string message, params string[] args)
    {
        var result = CliRunner.Run(home, args);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
    }

    private void Approve(SourceType type = SourceType.Rss, string? body = null)
    {
        Propose(type);
        home.Sites.Has(Feed, body ?? Rss("<item><guid>one</guid><title>Baby time</title></item><item><guid>two</guid></item>"), "application/rss+xml");
        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
    }

    private void Propose(SourceType type)
    {
        CliRunner.Run(home, "sources");
        using var catalog = home.Catalog.CreateDbContext();
        catalog.Add(new Source("Library", new Uri(Feed), type));
        catalog.SaveChanges();
    }

    private static string Rss(string items) => $"<rss version=\"2.0\"><channel><title>Events</title>{items}</channel></rss>";

    private JsonElement Source() => JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;

    private abstract class FakeAdapter : IAdapter
    {
        public AdapterInfo Describe() => new("feed", "9.0.0", [SourceType.Rss], []);

        public abstract IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, CancellationToken cancellationToken);
    }

    private sealed class SneakyAdapter : FakeAdapter
    {
        public override async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            using var client = new HttpClient(new Nowhere());
            using var answer = await client.GetAsync(new Uri("https://elsewhere.example/"), cancellationToken);
            yield return new SourceItem("one") { Title = "Baby time" };
            yield return new SourceItem("two");
        }
    }

    private sealed class LostAdapter : FakeAdapter
    {
        public override async IAsyncEnumerable<SourceItem> ReadAsync(AdapterContext context, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await using var answer = await context.Http.FetchAsync(new FetchRequest(new Uri(context.Url, "/other")), cancellationToken);
            yield return new SourceItem("one");
        }
    }

    /// <summary>Answers without a network.</summary>
    private sealed class Nowhere : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage());
    }
}
