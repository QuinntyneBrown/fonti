// Acceptance Test
// Traces to: L2-020, L2-039, L2-040, L2-042, L2-049, L2-050, L2-055
// Description: a job writes only the events its profile covers, in Oggio's import format, the run
// record counts what it left out and why, and the source keeps the categories it has written in.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Fonti.Testing;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class OggioOutputTests : IDisposable
{
    private const string Csv = "https://data.example/events.csv";
    private const string Header = "id,title,start,end,venue,organiser,price,ages,url,description\n";
    private const string Storytime = "1,Baby storytime,2026-12-19T10:30:00,2026-12-19T11:00:00,\"Ajax Public Library, 55 Harwood Ave S, Ajax\",Ajax Public Library,Free,0-24 months,https://library.example/e/1,Songs and rhymes\n";

    private readonly TemporaryHome home = new();

    private string FinalFile => Path.Combine(home.Path, "output", "gta-pregnancy-early-years", "src_0001", "20261218T150000Z.json");

    public void Dispose() => home.Dispose();

    [Fact]
    public void Oggio_s_own_template_fits_Fonti_s_copy_of_the_format() =>
        Assert.Empty(OggioSchema.Problems($$"""{ "events": {{OggioSchema.Template}} }"""));

    [Fact]
    public void An_event_is_written_with_only_Oggio_s_fields()
    {
        Ready(Header + Storytime);
        home.Model.Sorts("Baby storytime", "drop-ins");

        Assert.Equal(0, CliRunner.Run(home, "run", "src_0001").ExitCode);

        var text = File.ReadAllText(FinalFile);
        var root = JsonDocument.Parse(text).RootElement;
        Assert.Equal(["events"], root.EnumerateObject().Select(p => p.Name));
        var written = Assert.Single(root.GetProperty("events").EnumerateArray());
        Assert.Equal(
            ["externalId", "title", "start", "end", "venue", "area", "organiser", "ageMin", "ageMax", "price", "category", "url"],
            written.EnumerateObject().Select(p => p.Name));
        Assert.Equal($"fonti:src_0001:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("1")))[..16]}", written.GetProperty("externalId").GetString());
        Assert.Equal("2026-12-19T10:30:00-05:00", written.GetProperty("start").GetString());
        Assert.Equal("Ajax", written.GetProperty("area").GetString());
        Assert.Equal("Drop-ins and play", written.GetProperty("category").GetString());
        Assert.Equal((0, 2, 0m), (written.GetProperty("ageMin").GetInt32(), written.GetProperty("ageMax").GetInt32(), written.GetProperty("price").GetDecimal()));
        Assert.Empty(OggioSchema.Problems(text));
        Assert.NotEqual(0xEF, File.ReadAllBytes(FinalFile)[0]);
    }

    [Fact]
    public void Items_the_profile_does_not_cover_are_left_out_and_counted()
    {
        Ready(Header + Storytime
            + "2,Toddler storytime,2026-12-19T10:30:00,,\"Hamilton Public Library, 55 York Blvd, Hamilton\",Hamilton Public Library,,,,\n"
            + "3,Junior science club,2026-12-19T13:00:00,,\"Toronto Public Library, Toronto\",,,Ages 4+,,\n"
            + "4,Parent circle,,,Toronto,,,,,\n"
            + "5,  baby STORYTIME ,2026-12-19T10:30:00,,Ajax,,,,,\n"
            + "6,Yesterday's class,2026-12-17T10:00:00,2026-12-17T11:00:00,Toronto,,,,,\n"
            + "7,Knitting for adults,2026-12-19T19:00:00,,Toronto,,,,,\n"
            + "8,Certification course for doulas,2026-12-20T09:00:00,,Toronto,,,,,\n");
        home.Model.Sorts("Toddler storytime", "drop-ins", "Outside").Sorts("Knitting for adults", null);

        var result = CliRunner.Run(home, "run", "src_0001");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Wrote 1 event to", result.Output);
        Assert.Contains("Left out 7: 3 Out of scope, 1 Outside the area, 1 Undated, 1 Ended, 1 Duplicate.", result.Output);
        Assert.Equal("Baby storytime", Assert.Single(Events()).GetProperty("title").GetString());
        var run = Runs().Last();
        Assert.Equal(1, run.Count);
        Assert.Equal(
            new Dictionary<string, int> { ["Out of scope"] = 3, ["Outside the area"] = 1, ["Undated"] = 1, ["Ended"] = 1, ["Duplicate"] = 1 },
            run.LeftOut);
    }

    [Fact]
    public void The_model_is_asked_only_about_items_the_rules_keep()
    {
        Ready(Header + Storytime + "4,Parent circle,,,Toronto,,,,,\n" + "3,Junior science club,2026-12-19T13:00:00,,Toronto,,,Ages 4+,,\n");

        CliRunner.Run(home, "run", "src_0001");

        var question = home.Model.Questions.Last();
        Assert.Contains("Baby storytime", question.Data);
        Assert.DoesNotContain("Parent circle", question.Data);
        Assert.DoesNotContain("Junior science club", question.Data);
        Assert.DoesNotContain("Baby storytime", question.Instructions);
    }

    [Fact]
    public void A_value_that_breaks_Oggio_s_rules_is_noted_in_the_run_record()
    {
        Ready(Header + "1,Baby storytime,2026-12-19T10:30:00,2026-12-19T09:00:00,Ajax,,,,,\n");

        CliRunner.Run(home, "run", "src_0001");

        Assert.False(Assert.Single(Events()).TryGetProperty("end", out _));
        Assert.Equal(["1: end is not after start, so it was left out."], Runs().Last().Notes);
    }

    [Fact]
    public void A_source_keeps_every_category_its_jobs_have_written_events_in()
    {
        Ready(Header + Storytime);
        home.Model.Sorts("Baby storytime", "drop-ins").Sorts("New parent circle", "parent-support", "Online");
        Assert.Equal(0, CliRunner.Run(home, "run", "src_0001").ExitCode);
        Assert.Equal(["Drop-ins and play"], Source().Categories);

        home.Sites.Has(Csv, Header + "2,New parent circle,2026-12-19T19:00:00,,Zoom,Toronto Public Health,,,,\n", "text/csv");
        Assert.Equal(0, CliRunner.Run(home, "run", "src_0001").ExitCode);

        Assert.Equal(["Drop-ins and play", "Postpartum and parent support"], Source().Categories);
    }

    [Fact]
    public void An_online_event_is_written_as_online()
    {
        Ready(Header + "1,New parent circle,2026-12-19T19:00:00,,Zoom,Toronto Public Health,,,,\n");
        home.Model.Sorts("New parent circle", "parent-support", "Online");

        CliRunner.Run(home, "run", "src_0001");

        var written = Assert.Single(Events());
        Assert.Equal(("Online", "Online"), (written.GetProperty("venue").GetString(), written.GetProperty("area").GetString()));
    }

    [Fact]
    public void An_area_the_venue_does_not_show_is_left_out()
    {
        Ready(Header + "1,Baby storytime,2026-12-19T10:30:00,,Central branch,,,,,\n");

        CliRunner.Run(home, "run", "src_0001");

        Assert.False(Assert.Single(Events()).TryGetProperty("area", out _));
    }

    private void Ready(string csv)
    {
        CliRunner.Run(home, "sources");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            var source = new Source("Open data", new Uri(Csv), SourceType.Csv);
            source.AddTo(new Topic("gta-pregnancy-early-years", "Pregnancy and the early years in the GTA"));
            catalog.Add(source);
            catalog.SaveChanges();
        }

        home.Sites.Has(Csv, csv, "text/csv");
        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "source", "src_0001", "--map", "key=id").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "record", "src_0001").ExitCode);
        Assert.Equal(0, CliRunner.Run(home, "adapter", "test", "src_0001").ExitCode);
    }

    private List<JsonElement> Events() => [.. JsonDocument.Parse(File.ReadAllText(FinalFile)).RootElement.GetProperty("events").EnumerateArray()];

    private Source Source()
    {
        using var catalog = home.Catalog.CreateDbContext();
        return catalog.Sources.Single();
    }

    private List<Run> Runs()
    {
        using var catalog = home.Catalog.CreateDbContext();
        return [.. catalog.Runs.OrderBy(r => r.Number)];
    }
}
