// Acceptance Test
// Traces to: L2-047, L2-046
// Description: a source a campaign approves by rule gets an adapter, a fixture, a test, a first job
// and a file without a command, then runs once a day. One it does not approve stays Proposed, and a
// source that cannot be set up does not stop the campaign.

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class CampaignPipelineTests : IDisposable
{
    private const string Profile = "gta-pregnancy-early-years";
    private const string Feed = "https://library.example/events.rss";
    private const string Page = "https://parks.example/events";
    private const string Terms = "https://library.example/terms";
    private const string Sentence = "You may use this site for any lawful purpose.";

    private readonly TemporaryHome home = new();

    public CampaignPipelineTests()
    {
        CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");
        home.Sites.Has(Feed, Rss(), "application/rss+xml").Has(Terms, $"<p>{Sentence}</p>");
        home.Model.Finds(Feed, Judgement()).Reads(Terms, "allows", Sentence)
            .Sorts("Baby storytime", "drop-ins", "Toronto").Sorts("Stroller walk", "fitness", "Toronto");
    }

    public void Dispose() => home.Dispose();

    [Fact]
    public void An_approved_source_gets_a_tested_adapter_a_first_job_and_a_file_without_a_command()
    {
        var result = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("found 1, 1 approved by rule, 0 awaiting review. 1 working adapter, 1 first job, 2 events written.", result.Output);
        var status = Status();
        Assert.Equal((1, 1, 2), (status.GetProperty("workingAdapters").GetInt32(), status.GetProperty("jobsRun").GetInt32(), status.GetProperty("eventsWritten").GetInt32()));
        var source = Source();
        Assert.Equal("feed", source.GetProperty("adapter").GetString());
        Assert.Equal(JsonValueKind.String, source.GetProperty("adapterTestedAt").ValueKind);
        Assert.Equal(24 * 60, source.GetProperty("everyMinutes").GetInt32());
        var files = Directory.GetFiles(Path.Combine(home.Path, "output", Profile, "src_0001"), "*.json");
        Assert.Equal(2, JsonDocument.Parse(File.ReadAllText(Assert.Single(files))).RootElement.GetProperty("events").GetArrayLength());
        Assert.Contains(Feed, home.Sites.Visits);
    }

    [Fact]
    public void A_candidate_that_is_not_approved_by_rule_stays_Proposed_for_review()
    {
        home.Model.Reads(Terms, "unclear", Sentence);

        var result = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Contains("found 1, 0 approved by rule, 1 awaiting review.", result.Output);
        Assert.Equal("Proposed", Source().GetProperty("state").GetString());
        Assert.Equal((0, 0), (Status().GetProperty("workingAdapters").GetInt32(), Status().GetProperty("jobsRun").GetInt32()));
        Assert.False(Directory.Exists(Path.Combine(home.Path, "output", Profile, "src_0001")));
    }

    [Fact]
    public void A_source_that_cannot_be_set_up_does_not_stop_the_campaign()
    {
        // A web page has no built-in adapter, and the agent writes none that passes.
        home.Sites.Has(Page, "<h2>Baby storytime</h2>")
            .Has("https://parks.example/terms", $"<p>{Sentence}</p>");
        home.Model.Finds(Page, Judgement("https://parks.example/terms", "Parks")).Reads("https://parks.example/terms", "allows", Sentence);

        var result = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Contains("  Could not set up src_0002: no adapter passed its test", result.Output);
        Assert.Contains("ended: Plan complete", result.Output);
        Assert.Equal((2, 1, 1), (Status().GetProperty("approvedByRule").GetInt32(), Status().GetProperty("workingAdapters").GetInt32(), Status().GetProperty("sourcesFailed").GetInt32()));
        Assert.Equal(24 * 60, Source().GetProperty("everyMinutes").GetInt32());
        var failed = JsonDocument.Parse(CliRunner.Run(home, "source", "src_0002", "--json").Output).RootElement;
        Assert.StartsWith("Could not be set up: no adapter passed its test", failed.GetProperty("attention").GetString());
        Assert.Single(Regex.Matches(result.Output, "Could not set up src_0002"));
    }

    [Fact]
    public async Task Requests_made_by_discovery_and_the_pipeline_count_against_the_day_s_budget()
    {
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile, "--max-requests-per-day", "4"));
        await home.Clock.TimerSetAtLeast(TimeSpan.FromHours(1)).WaitAsync(TimeSpan.FromSeconds(30));

        var status = Status();

        Assert.Equal("Waiting for tomorrow's budget", status.GetProperty("state").GetString());
        Assert.Equal(4, status.GetProperty("requestsToday").GetInt32());
        Assert.True(home.Sites.Visits.Count <= 4);
        CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        home.Clock.Advance(TimeSpan.FromSeconds(5));
        await running.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Tokens_the_model_uses_count_against_the_day_s_budget()
    {
        CliRunner.Run(home, "config", "set", "max-tokens-per-day", "100");
        home.Model.TokensPerAnswer = 30;
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile));
        await home.Clock.TimerSetAtLeast(TimeSpan.FromHours(1)).WaitAsync(TimeSpan.FromSeconds(30));

        var status = Status();

        Assert.Equal("Waiting for tomorrow's budget", status.GetProperty("state").GetString());
        Assert.InRange(status.GetProperty("tokensToday").GetInt64(), 100, 120);
        CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        home.Clock.Advance(TimeSpan.FromSeconds(5));
        await running.WaitAsync(TimeSpan.FromSeconds(30));
    }

    private object Judgement(string terms = Terms, string name = "Library") => new
    {
        useful = true, name, description = "Events", reason = "It lists baby events", access = "open", terms_url = terms,
        items = new[] { new { title = "Baby storytime", fits = true, start = home.Clock.GetUtcNow().AddDays(2).ToString("yyyy-MM-ddTHH:mm:sszzz") } },
    };

    private static string Rss() =>
        "<rss version=\"2.0\" xmlns:ev=\"http://purl.org/rss/1.0/modules/event/\"><channel><title>Events</title>"
        + "<item><guid>1</guid><title>Baby storytime</title><ev:startdate>2026-12-20T15:30:00Z</ev:startdate></item>"
        + "<item><guid>2</guid><title>Stroller walk</title><ev:startdate>2026-12-21T15:30:00Z</ev:startdate></item>"
        + "</channel></rss>";

    private JsonElement Status() => JsonDocument.Parse(CliRunner.Run(home, "campaign", "status", "cmp_0001", "--json").Output).RootElement;

    private JsonElement Source() => JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;
}
