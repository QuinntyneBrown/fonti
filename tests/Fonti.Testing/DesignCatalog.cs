using Fonti.Domain.Campaigns;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;

namespace Fonti.Testing;

/// <summary>
/// The example of the Find by tag design (L2-079): 14 tags, and 14 records that hold them, which
/// are 7 sources, 4 job runs and 3 campaigns. Prenatal and Toronto together find 5 of them.
/// </summary>
public static class DesignCatalog
{
    public const string Profile = "gta-pregnancy-early-years";

    /// <summary>The tags in the order the design lists them: tag_0001 is Prenatal and tag_0009 is Online.</summary>
    private static readonly (string Name, TagColour Colour)[] Tags =
    [
        ("Prenatal", TagColour.Plum), ("Toronto", TagColour.Sky), ("EarlyON", TagColour.Spring), ("Newborn", TagColour.Amber),
        ("Postpartum", TagColour.Clay), ("Free", TagColour.Spring), ("Drop-in", TagColour.Slate), ("Drop-ins", TagColour.Slate),
        ("Online", TagColour.Sky), ("Library", TagColour.Amber), ("Peel", TagColour.Clay), ("Breastfeeding", TagColour.Plum),
        ("For fathers", TagColour.Slate), ("Twins", TagColour.Amber),
    ];

    /// <summary>
    /// Fills an empty catalog. Sources are src_0001 to src_0007 and are all proposed; the second is
    /// private. Jobs are run_0001 to run_0004, of the first four sources, and the second failed.
    /// run_0005 is a discovery, which is not a job. Campaigns are cmp_0001 to cmp_0003, all running.
    /// </summary>
    public static void Seed(FakeCatalog into, DateTimeOffset now)
    {
        using var catalog = into.CreateDbContext();
        var tags = Tags.Select(t => new Tag(t.Name, now, t.Colour)).ToList();
        catalog.AddRange(tags);
        (string Name, string Url, string Tags)[] sources =
        [
            ("Toronto Public Health", "https://toronto.example/health/prenatal", "Prenatal Toronto Free"),
            ("Mount Sinai prenatal classes", "https://sinaihealth.example/patient-education", "Prenatal Toronto Online"),
            ("EarlyON Toronto programs", "https://toronto.example/data/earlyon", "EarlyON Toronto Drop-in Free Newborn"),
            ("Peel Public Health prenatal classes", "https://peelregion.example/health", "Prenatal Peel Free"),
            ("Brampton Library storytimes", "https://bramptonlibrary.example/events", "Library Peel Drop-ins Newborn"),
            ("La Leche League Canada online meetings", "https://lllc.example/meetings", "Breastfeeding Online Postpartum"),
            ("Toronto Public Library Events", "https://torontopubliclibrary.example/rss", "Library Toronto Drop-in Free"),
        ];
        foreach (var (name, url, _) in sources)
        {
            var source = new Source(name, new Uri(url), SourceType.Rss);
            if (name.StartsWith("Mount Sinai", StringComparison.Ordinal))
            {
                source.SetVisibility(Visibility.Private);
            }

            catalog.Add(source);
        }

        var health = new Run(RunKind.Job, "src_0001", null, now.AddHours(-2));
        health.Succeed(14, "health.json", 3, now.AddHours(-2).AddSeconds(9));
        var sinai = new Run(RunKind.Job, "src_0002", null, now.AddMinutes(-20));
        sinai.Fail("HTTP 403 Forbidden", 1, now.AddMinutes(-19));
        var earlyOn = new Run(RunKind.Job, "src_0003", null, now.AddHours(-1));
        earlyOn.Succeed(506, "earlyon.json", 12, now.AddHours(-1).AddSeconds(40));
        var peel = new Run(RunKind.Job, "src_0004", null, now.AddHours(-3));
        peel.Succeed(12, "peel.json", 2, now.AddHours(-3).AddSeconds(5));
        // Jobs show from the newest: Sinai's, then EarlyON's, Toronto Public Health's and Peel's.
        catalog.AddRange(health, sinai, earlyOn, peel);
        // A discovery run is not a job, so it is never found.
        catalog.Add(new Run(RunKind.Discovery, null, Profile, now.AddDays(-1)));
        for (var i = 3; i >= 1; i--)
        {
            catalog.Add(new Campaign(Profile, [new CampaignStep("Toronto", "prenatal", "hospital", "prenatal classes Toronto")], TimeSpan.FromHours(1), now.AddDays(-i), 100, 100));
        }

        catalog.SaveChanges();
        var records = sources.Select((s, i) => (RecordKind.Source, $"src_{i + 1:0000}", s.Tags)).Concat(
        [
            (RecordKind.Job, "run_0001", "Prenatal Toronto"), (RecordKind.Job, "run_0002", "Prenatal Toronto Online"),
            (RecordKind.Job, "run_0003", "EarlyON Toronto"), (RecordKind.Job, "run_0004", "Prenatal Peel"),
            (RecordKind.Campaign, "cmp_0001", "Prenatal Toronto Free"), (RecordKind.Campaign, "cmp_0002", "Postpartum Breastfeeding Newborn Online"),
            (RecordKind.Campaign, "cmp_0003", "Peel Drop-ins Drop-in"),
        ]);
        foreach (var (kind, id, held) in records)
        {
            catalog.AddRange(held.Split(' ').Select((name, position) => new TagAssignment(kind, id, tags.Single(t => t.Name == name), position)));
        }

        catalog.SaveChanges();
    }
}
