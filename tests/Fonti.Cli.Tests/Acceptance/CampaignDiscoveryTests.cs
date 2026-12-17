// Acceptance Test
// Traces to: L2-045, L2-047
// Description: each step of a campaign searches for its own query with the profile, saves what it
// finds and approves it by rule, and the campaign counts it.

using System.Text.Json;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class CampaignDiscoveryTests : IDisposable
{
    private const string Page = "https://library.example/events";
    private const string Terms = "https://library.example/terms";
    private const string Sentence = "You may use this site for any lawful purpose.";

    private readonly TemporaryHome home = new();

    public CampaignDiscoveryTests()
    {
        CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");
        home.Sites.Has(Page, "<h2>Baby storytime</h2>").Has(Terms, $"<p>{Sentence}</p>");
        home.Model.Finds(Page, new
        {
            useful = true, name = "Library", description = "Events", reason = "It lists baby events", access = "open", terms_url = Terms,
            items = new[] { new { title = "Baby storytime", fits = true, start = home.Clock.GetUtcNow().AddDays(2).ToString("yyyy-MM-ddTHH:mm:sszzz") } },
        }).Reads(Terms, "allows", Sentence);
    }

    public void Dispose() => home.Dispose();

    [Fact]
    public void Each_step_searches_its_own_query_and_the_campaign_counts_what_it_found()
    {
        var result = CliRunner.Run(home, "campaign", "start", "gta-pregnancy-early-years");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Step 1 of 300, Mississauga · ", result.Output);
        Assert.Contains("found 1, 1 approved by rule, 0 awaiting review.", result.Output);
        var status = JsonDocument.Parse(CliRunner.Run(home, "campaign", "status", "cmp_0001", "--json").Output).RootElement;
        Assert.Equal((1, 1, 300), (status.GetProperty("candidatesFound").GetInt32(), status.GetProperty("approvedByRule").GetInt32(), status.GetProperty("stepsDone").GetInt32()));
        var searches = home.Model.Searches;
        Assert.Equal(300, searches.Count);
        Assert.Equal("prenatal classes Mississauga", Query(searches[0]));
        Assert.EndsWith("Toronto", Query(searches[12]));
        Assert.Equal(300, searches.Select(Query).Distinct().Count());
    }

    private static string? Query(Fonti.Agent.ModelQuestion question) => (string?)System.Text.Json.Nodes.JsonNode.Parse(question.Data)!["search"]!["query"];
}
