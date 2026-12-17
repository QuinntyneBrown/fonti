// Acceptance Test
// Traces to: L2-009, L2-010, L2-025
// Description: the owner approves, rejects and retires sources, says what their terms allow before
// approving, and a source that is not approved, or whose terms forbid it, does not run.

using System.Text.Json;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class ReviewCommandTests : IDisposable
{
    private const string Forbidden = "This source's terms forbid automated access.";

    private readonly TemporaryHome home = new();

    public ReviewCommandTests() => CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");

    public void Dispose() => home.Dispose();

    [Fact]
    public void Approving_a_proposed_source_records_the_time_and_the_verdict()
    {
        Propose();
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        var result = CliRunner.Run(home, "approve", "src_0001", "--terms", "silent");

        Assert.Equal((0, "src_0001 is approved."), (result.ExitCode, result.Output.Trim()));
        var source = Source();
        Assert.Equal(("Approved", "silent"), (source.GetProperty("state").GetString(), source.GetProperty("terms").GetString()));
        Assert.InRange(source.GetProperty("approvedAt").GetDateTimeOffset(), before, DateTimeOffset.UtcNow);
    }

    [Fact]
    public void A_source_with_terms_is_not_approved_before_they_are_judged()
    {
        Propose();

        Refused("--terms", "approve", "src_0001");

        Assert.Contains("https://library.example/terms", CliRunner.Run(home, "approve", "src_0001").Error);
        Assert.Equal("Proposed", State());
    }

    [Fact]
    public void A_source_without_known_terms_needs_no_verdict()
    {
        Propose(terms: null);

        Assert.Equal(0, CliRunner.Run(home, "approve", "src_0001").ExitCode);
        Assert.Equal("Approved", State());
    }

    [Fact]
    public void Terms_that_forbid_automated_access_refuse_approval_from_then_on()
    {
        Propose();

        Refused(Forbidden, "approve", "src_0001", "--terms", "forbids");
        Refused(Forbidden, "approve", "src_0001");

        Assert.Equal(("Proposed", "forbids"), (State(), Source().GetProperty("terms").GetString()));
    }

    [Fact]
    public void A_verdict_that_does_not_exist_is_refused()
    {
        Propose();

        Refused("silent", "approve", "src_0001", "--terms", "maybe");
    }

    [Fact]
    public void Rejecting_records_the_reason()
    {
        Propose();

        var result = CliRunner.Run(home, "reject", "src_0001", "--reason", " Outside the GTA ");

        Assert.Equal((0, "src_0001 is rejected."), (result.ExitCode, result.Output.Trim()));
        Assert.Equal(("Rejected", "Outside the GTA"), (State(), Source().GetProperty("rejectedReason").GetString()));
        Assert.Equal(JsonValueKind.String, Source().GetProperty("rejectedAt").ValueKind);
    }

    [Theory]
    [InlineData]
    [InlineData("--reason", "")]
    [InlineData("--reason", "  ")]
    public void Rejecting_needs_a_reason(params string[] reason)
    {
        Propose();

        Refused("reason", ["reject", "src_0001", .. reason]);

        Assert.Equal("Proposed", State());
    }

    [Fact]
    public void A_retired_source_keeps_its_history_and_cannot_run()
    {
        Propose();
        CliRunner.Run(home, "approve", "src_0001", "--terms", "allows");
        using (var catalog = home.Catalog.CreateDbContext())
        {
            catalog.Add(new Run(RunKind.Job, "src_0001", "libraries", DateTimeOffset.UtcNow));
            catalog.SaveChanges();
        }

        var result = CliRunner.Run(home, "retire", "src_0001");

        Assert.Equal((0, "src_0001 is retired."), (result.ExitCode, result.Output.Trim()));
        Assert.Equal("Retired", State());
        Assert.Equal(1, Source().GetProperty("runs").GetArrayLength());
        Refused("Approve this source before running it.", "run", "src_0001");
    }

    [Theory]
    [InlineData("Only an approved source can be retired. This one is proposed.", "", "retire")]
    [InlineData("Only a proposed source can be approved. This one is rejected.", "reject", "approve")]
    [InlineData("Only a proposed source can be approved. This one is retired.", "approve retire", "approve")]
    [InlineData("Only a proposed or approved source can be rejected. This one is retired.", "approve retire", "reject")]
    public void A_source_that_was_rejected_or_retired_stays_so(string message, string before, string command)
    {
        Propose(terms: null);
        foreach (var earlier in before.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            Assert.Equal(0, Review(earlier).ExitCode);
        }

        var state = State();

        var result = Review(command);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
        Assert.Equal(state, State());
    }

    [Fact]
    public void An_approved_source_can_still_be_rejected()
    {
        Propose(terms: null);
        Review("approve");

        Assert.Equal(0, Review("reject").ExitCode);
        Assert.Equal("Rejected", State());
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject", "--reason", "x")]
    [InlineData("retire")]
    [InlineData("run")]
    public void An_ID_that_does_not_exist_is_refused(string command, params string[] options) =>
        Refused("No source with that ID.", [command, "src_0099", .. options]);

    [Fact]
    public void A_source_that_is_not_approved_makes_no_request()
    {
        Propose();

        Refused("Approve this source before running it.", "run", "src_0001");

        Assert.Empty(home.Sites.Visits);
        Assert.Equal("No runs yet.", CliRunner.Run(home, "runs").Output.Trim());
    }

    [Fact]
    public void An_approved_source_whose_terms_turn_out_to_forbid_it_does_not_run()
    {
        Propose();
        CliRunner.Run(home, "approve", "src_0001", "--terms", "silent");

        Refused(Forbidden, "approve", "src_0001", "--terms", "forbids");

        Refused(Forbidden, "run", "src_0001");
        Assert.Empty(home.Sites.Visits);
    }

    [Fact]
    public void A_rejected_source_that_is_found_again_stays_rejected()
    {
        Propose();
        Review("reject");

        Propose();

        Assert.Equal("Rejected", State());
    }

    [Fact]
    public void The_result_can_be_printed_as_JSON()
    {
        Propose();

        var json = JsonDocument.Parse(CliRunner.Run(home, "approve", "src_0001", "--terms", "allows", "--json").Output).RootElement;

        Assert.Equal(("src_0001", "Approved"), (json.GetProperty("id").GetString(), json.GetProperty("state").GetString()));
    }

    [Fact]
    public void The_review_is_shown_with_the_source()
    {
        Propose();
        CliRunner.Run(home, "approve", "src_0001", "--terms", "silent");

        var text = CliRunner.Run(home, "source", "src_0001").Output;

        Assert.Matches(@"Approved\s+\d{4}-\d\d-\d\d", text);
        Assert.Contains("Say nothing about automated access", text);
    }

    private CliResult Review(string command) =>
        CliRunner.Run(home, command == "reject" ? ["reject", "src_0001", "--reason", "Not for parents"] : [command, "src_0001"]);

    private void Refused(string message, params string[] args)
    {
        var result = CliRunner.Run(home, args);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
    }

    /// <summary>Finds the source as a discovery does.</summary>
    private void Propose(string? terms = "https://library.example/terms")
    {
        const string page = "https://library.example/events";
        home.Model.Finds(page, new
        {
            useful = true, name = "Library", description = "Events", reason = "It lists events", access = "open", terms_url = terms,
            items = new[] { new { title = "Storytime" } },
        });
        home.Sites.Has(page, "<h2>Storytime</h2>");
        CliRunner.Run(home, "discover", "Libraries");
        home.Sites.Visits.Clear();
        using var catalog = home.Catalog.CreateDbContext();
        catalog.RemoveRange(catalog.Runs);
        catalog.SaveChanges();
        Assert.Single(catalog.Sources);
    }

    private string? State() => Source().GetProperty("state").GetString();

    private JsonElement Source() => JsonDocument.Parse(CliRunner.Run(home, "source", "src_0001", "--json").Output).RootElement;
}
