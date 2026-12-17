// Acceptance Test
// Traces to: L2-038
// Description: a profile file is checked when it is loaded, and every problem is named with its
// JSON path. The files are what is under test, so they go to a temporary folder.

using System.Text.Json.Nodes;
using Fonti.Application;
using Fonti.Application.Profiles;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Profiles;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class ProfileFileTests : IDisposable
{
    private readonly DataFolder folder = new(Path.Combine(Path.GetTempPath(), $"fonti-test-{Guid.NewGuid():N}"));
    private readonly ProfileFiles profiles;

    public ProfileFileTests()
    {
        folder.Create();
        profiles = new ProfileFiles(folder);
    }

    public void Dispose() => Directory.Delete(folder.Root, recursive: true);

    [Fact]
    public async Task A_profile_is_loaded_in_full()
    {
        Save(Valid());

        var profile = await profiles.LoadAsync("book-clubs", default);

        Assert.Equal(("book-clubs", "Book clubs", "Book clubs that meet in person"), (profile.Id, profile.Name, profile.Description));
        Assert.Equal("Peel", profile.Area.Name);
        Assert.Equal(["Mississauga", "Brampton"], profile.Area.Municipalities);
        Assert.Equal(("Adult readers", "Any age"), (profile.Audience, Assert.Single(profile.LifeStages)));
        var category = Assert.Single(profile.Categories);
        Assert.Equal(("meetings", "Meetings", "Dated meetings", "Monthly book club"),
            (category.Id, category.Name, category.Description, Assert.Single(category.Examples)));
        var query = Assert.Single(profile.SeedQueries);
        Assert.Equal(("book club {municipality}", "meetings", "Public libraries"), (query.Query, query.Category, query.Organisation));
        Assert.Equal("webinar replay", Assert.Single(profile.ExcludedPhrases));
        Assert.Equal(("America/Toronto", false), (profile.TimeZone, profile.AutoApprove));
        Assert.Equal((24, 5000, 100000L, 12), (profile.Campaign.DurationHours, profile.Campaign.MaxRequestsPerDay,
            profile.Campaign.MaxTokensPerDay, profile.Campaign.SourceIntervalHours));
    }

    [Fact]
    public async Task Every_problem_is_named_with_its_path()
    {
        var json = Valid();
        json["categories"]![0]!.AsObject().Remove("name");
        json["campaign"]!["maxRequestsPerDay"] = 150000;
        json["audiance"] = "Typing mistake";
        Save(json);

        var problems = (await Refused()).Problems;

        Assert.Equal(3, problems.Count);
        Assert.Contains("$.categories[0].name is missing.", problems);
        Assert.Contains(problems, p => p.StartsWith("$.campaign.maxRequestsPerDay: ") && p.Contains("100000"));
        Assert.Contains("$.audiance is not a known property.", problems);
    }

    [Theory]
    [InlineData("id", "\"other\"", "$.id")]
    [InlineData("timeZone", "\"Toronto\"", "$.timeZone")]
    [InlineData("seedQueries", """[{ "query": "club {municipality}", "category": "sales", "organisation": "Shops" }]""", "$.seedQueries[0].category")]
    [InlineData("seedQueries", """[{ "query": "club", "category": "meetings", "organisation": "Shops" }]""", "$.seedQueries[0].query must contain {municipality}.")]
    [InlineData("audience", "\" \"", "$.audience is blank.")]
    [InlineData("id", "\"Book Clubs\"", "$.id can have only lowercase letters, digits and single hyphens.")]
    [InlineData("categories", """[{ "id": "meetings", "name": "A", "description": "A", "examples": ["A"] }, { "id": "meetings", "name": "B", "description": "B", "examples": ["B"] }]""", "$.categories[1].id")]
    [InlineData("categories", """[{ "id": "meetings", "name": "A", "description": "A", "examples": ["A"] }, { "id": "b", "name": "a", "description": "B", "examples": ["B"] }]""", "$.categories[1].name")]
    [InlineData("categories", "[]", "$.categories")]
    [InlineData("autoApprove", "\"yes\"", "$.autoApprove")]
    public async Task A_value_that_cannot_work_is_refused(string property, string value, string path)
    {
        var json = Valid();
        json[property] = JsonNode.Parse(value);
        Save(json);

        Assert.StartsWith(path, Assert.Single((await Refused()).Problems));
    }

    [Theory]
    [InlineData("{ \"id\": ")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"id\": \"a\", \"id\": \"b\" }")]
    public async Task A_file_that_is_not_a_JSON_object_is_refused(string text)
    {
        File.WriteAllText(FilePath, text);

        Assert.StartsWith("$", Assert.Single((await Refused()).Problems));
    }

    [Fact]
    public async Task A_change_to_the_file_is_read_at_the_next_load()
    {
        Save(Valid());
        await profiles.LoadAsync("book-clubs", default);
        var changed = Valid();
        changed["name"] = "Reading groups";
        Save(changed);

        Assert.Equal("Reading groups", (await profiles.LoadAsync("book-clubs", default)).Name);
    }

    [Theory]
    [InlineData("knitting")]
    [InlineData("../config")]
    [InlineData("")]
    public async Task A_profile_that_does_not_exist_is_invalid_input(string id)
    {
        File.WriteAllText(folder.Config, "{}");

        var failure = await Assert.ThrowsAsync<InvalidInputException>(() => profiles.LoadAsync(id, default));

        Assert.Equal("No profile with that ID.", failure.Message);
    }

    private string FilePath => Path.Combine(folder.Profiles, "book-clubs.json");

    private void Save(JsonObject json) => File.WriteAllText(FilePath, json.ToJsonString());

    private Task<InvalidProfileException> Refused() =>
        Assert.ThrowsAsync<InvalidProfileException>(() => profiles.LoadAsync("book-clubs", default));

    private static JsonObject Valid() => JsonNode.Parse("""
        {
          "id": "book-clubs",
          "name": "Book clubs",
          "description": "Book clubs that meet in person",
          "area": { "name": "Peel", "municipalities": ["Mississauga", "Brampton"] },
          "audience": "Adult readers",
          "lifeStages": ["Any age"],
          "categories": [{ "id": "meetings", "name": "Meetings", "description": "Dated meetings", "examples": ["Monthly book club"] }],
          "seedQueries": [{ "query": "book club {municipality}", "category": "meetings", "organisation": "Public libraries" }],
          "excludedPhrases": ["webinar replay"],
          "timeZone": "America/Toronto",
          "autoApprove": false,
          "campaign": { "durationHours": 24, "maxRequestsPerDay": 5000, "maxTokensPerDay": 100000, "sourceIntervalHours": 12 }
        }
        """)!.AsObject();
}
