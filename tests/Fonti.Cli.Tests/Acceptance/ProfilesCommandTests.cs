// Acceptance Test
// Traces to: L2-038
// Description: fonti profiles lists each profile with its number of sources and its last campaign,
// and a profile with problems stops the command.

using System.Text.Json;
using Fonti.Domain.Campaigns;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public class ProfilesCommandTests
{
    private const string First = "gta-pregnancy-early-years";

    [Fact]
    public void The_shipped_profile_is_listed_on_first_use()
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "profiles");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Matches(@"^ID\s+NAME\s+SOURCES\s+LAST CAMPAIGN", lines[0]);
        Assert.Matches($@"^{First}\s+Pregnancy and the early years in the GTA\s+0\s+None yet", lines[1]);
    }

    [Fact]
    public void Only_the_profiles_own_sources_are_counted()
    {
        using var home = new TemporaryHome();
        CliRunner.Run(home, "profiles");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var profile = new Topic(First, "Pregnancy and the early years in the GTA");
            var other = new Topic("book-clubs", "Book clubs");
            catalog.Sources.AddRange(Source(1, profile), Source(2, profile, other), Source(3, other));
            catalog.SaveChanges();
        }

        var listed = Assert.Single(JsonDocument.Parse(CliRunner.Run(home, "profiles", "--json").Output).RootElement.EnumerateArray());

        Assert.Equal((First, 2), (listed.GetProperty("id").GetString(), listed.GetProperty("sources").GetInt32()));
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("lastCampaign").ValueKind);
    }

    [Fact]
    public void Each_profile_shows_its_newest_campaign()
    {
        using var home = new TemporaryHome();
        CliRunner.Run(home, "profiles");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
            var older = new Campaign(First, [new CampaignStep("Toronto", "prenatal", "hospital", "prenatal classes Toronto")], TimeSpan.FromHours(1), at.AddDays(-3), 100, 100);
            older.Finish(Campaign.PlanComplete, at.AddDays(-3));
            var newer = new Campaign(First, [new CampaignStep("Toronto", "prenatal", "hospital", "prenatal classes Toronto")], TimeSpan.FromHours(1), at, 100, 100);
            newer.Stop(at);
            catalog.Campaigns.AddRange(older, newer);
            catalog.SaveChanges();
        }

        var text = CliRunner.Run(home, "profiles").Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)[1];
        var listed = Assert.Single(JsonDocument.Parse(CliRunner.Run(home, "profiles", "--json").Output).RootElement.EnumerateArray());

        Assert.EndsWith("cmp_0002 · Stopped", text.TrimEnd());
        Assert.Equal("cmp_0002", listed.GetProperty("lastCampaign").GetProperty("id").GetString());
        Assert.Equal("stopped", listed.GetProperty("lastCampaign").GetProperty("state").GetString());
    }

    [Fact]
    public void A_profile_with_problems_stops_the_command()
    {
        using var home = new TemporaryHome();
        CliRunner.Run(home, "profiles");
        var file = Path.Combine(home.Path, "profiles", $"{First}.json");
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"name\": \"Health care\",", string.Empty));
        File.WriteAllText(Path.Combine(home.Path, "profiles", "broken.json"), "{");

        var result = CliRunner.Run(home, "profiles");

        Assert.Equal((1, string.Empty), (result.ExitCode, result.Output));
        Assert.Contains($"{First}.json", result.Error);
        Assert.Contains("$.categories[1].name is missing.", result.Error);
        Assert.Contains("broken.json", result.Error);
    }

    private static Source Source(int number, params Topic[] topics)
    {
        var source = new Source($"Source {number}", new Uri($"https://library.example/{number}"), SourceType.Rss);
        foreach (var topic in topics)
        {
            source.AddTo(topic);
        }

        return source;
    }
}
