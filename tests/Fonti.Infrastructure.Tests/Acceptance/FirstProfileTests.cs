// Acceptance Test
// Traces to: L2-038, L2-040, L2-041, L2-042, L2-043, L2-048
// Description: the profile that Fonti ships is installed into an empty profiles folder, and has the
// scope, categories, area and searches that the requirements give it.

using Fonti.Domain.Profiles;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Profiles;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class FirstProfileTests : IDisposable
{
    private readonly DataFolder folder = new(Path.Combine(Path.GetTempPath(), $"fonti-test-{Guid.NewGuid():N}"));
    private readonly ProfileFiles profiles;

    public FirstProfileTests()
    {
        folder.Create();
        profiles = new ProfileFiles(folder);
    }

    public void Dispose() => Directory.Delete(folder.Root, recursive: true);

    [Fact]
    public async Task It_covers_pregnancy_to_the_third_birthday()
    {
        var profile = await First();

        Assert.Equal("Pregnancy and the early years in the GTA", profile.Name);
        Assert.Equal("People who are pregnant and new parents; mothers first, partners welcome", profile.Audience);
        Assert.Equal(["Pregnancy", "Birth and the newborn weeks", "The first year", "Toddlers up to the third birthday"], profile.LifeStages);
        Assert.Equal("America/Toronto", profile.TimeZone);
        Assert.True(profile.AutoApprove);
        Assert.Equal((72, 20000), (profile.Campaign.DurationHours, profile.Campaign.MaxRequestsPerDay));
    }

    [Fact]
    public async Task Its_8_categories_are_in_order() => Assert.Equal(
        [
            "Prenatal classes and workshops", "Health care", "Postpartum and parent support", "Drop-ins and play",
            "Stroller and fitness", "Baby shows and fairs", "Clothing, gear and stroller sales", "Childcare",
        ],
        (await First()).Categories.Select(c => c.Name));

    [Fact]
    public async Task Its_area_is_the_25_municipalities_in_search_order() => Assert.Equal(
        [
            "Mississauga", "Toronto", "Brampton", "Caledon",
            "Markham", "Vaughan", "Oakville", "Richmond Hill", "Burlington", "Oshawa", "Whitby", "Milton", "Ajax", "Clarington",
            "Pickering", "Newmarket", "Halton Hills", "Aurora", "Whitchurch-Stouffville", "Georgina", "East Gwillimbury", "King",
            "Scugog", "Uxbridge", "Brock",
        ],
        (await First()).Area.Municipalities);

    [Fact]
    public async Task Its_plan_covers_every_kind_of_organisation_and_category_in_every_municipality()
    {
        string[] organisations =
        [
            "EarlyON Child and Family Centres", "Public libraries", "Municipal recreation departments", "Public health units",
            "Hospitals and birth centres", "Midwifery practices and community health centres",
            "Family resource and parent support organisations", "Licensed childcare operators", "Baby and maternity shows",
            "Children's consignment and resale sales",
        ];
        var profile = await First();

        var plan = profile.PlanSearches();

        foreach (var municipality in profile.Area.Municipalities)
        {
            var searches = plan.Where(s => s.Municipality == municipality).ToList();
            Assert.Empty(organisations.Except(searches.Select(s => s.Organisation)));
            Assert.Empty(profile.Categories.Except(searches.Select(s => s.Category)));
            Assert.All(searches, s => Assert.Contains(municipality, s.Query));
        }

        Assert.Equal(plan.Count, plan.Distinct().Count());
        Assert.DoesNotContain(plan, s => s.Query.Contains('{'));
        Assert.Equal(profile.Area.Municipalities, plan.Select(s => s.Municipality).Distinct());
    }

    [Fact]
    public async Task It_never_replaces_the_owners_files()
    {
        var file = Path.Combine(folder.Profiles, "gta-pregnancy-early-years.json");
        await profiles.InstallAsync(default);
        var shipped = File.ReadAllText(file);
        File.WriteAllText(file, shipped.Replace("\"autoApprove\": true", "\"autoApprove\": false"));

        Assert.False((await First()).AutoApprove);
        File.Move(file, Path.Combine(folder.Profiles, "mine.json"));
        await profiles.InstallAsync(default);
        Assert.False(File.Exists(file));
    }

    private async Task<Profile> First()
    {
        await profiles.InstallAsync(default);
        return await profiles.LoadAsync("gta-pregnancy-early-years", default);
    }
}
