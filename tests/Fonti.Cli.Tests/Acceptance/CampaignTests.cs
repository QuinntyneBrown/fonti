// Acceptance Test
// Traces to: L2-044, L2-045
// Description: a campaign plans one step per seed query in each municipality in order, saves a
// checkpoint after every step, stops at a checkpoint when asked, carries on after a stop or a crash
// without repeating a finished step, and ends when its plan is done or its time is up.

using System.Text.Json;
using Fonti.Application.Campaigns;
using Fonti.Domain.Campaigns;
using Fonti.Testing;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class CampaignTests : IDisposable
{
    private const string Profile = "gta-pregnancy-early-years";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly TemporaryHome home = new() { Steps = new FakeCampaignSteps() };

    public CampaignTests() => CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");

    public void Dispose() => home.Dispose();

    private FakeCampaignSteps Steps => home.Steps!;

    [Fact]
    public void The_plan_starts_with_Mississauga_then_Toronto_then_Brampton_and_Caledon()
    {
        var result = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Started cmp_0001 for gta-pregnancy-early-years: 300 steps, for 3 days.", result.Output);
        var municipalities = Steps.Ran.Select(s => s.Municipality).Distinct().ToList();
        Assert.Equal(["Mississauga", "Toronto", "Brampton", "Caledon", "Markham"], municipalities[..5]);
        Assert.Equal(25, municipalities.Count);
        Assert.All(Steps.Ran.Take(12), s => Assert.Contains("Mississauga", s.Query));
        Assert.Equal(300, Steps.Ran.Count);
        Assert.Contains("Step 1 of 300, Mississauga · ", result.Output);
    }

    [Fact]
    public void With_json_the_result_is_one_document_and_the_progress_goes_to_standard_error()
    {
        Steps.OnStep = _ => home.Clock.Advance(TimeSpan.FromMinutes(30));

        var result = CliRunner.Run(home, "campaign", "start", Profile, "--for", "1h", "--json");

        Assert.Equal(0, result.ExitCode);
        var campaign = JsonDocument.Parse(result.Output).RootElement;
        Assert.Equal(("cmp_0001", "Ended: Time is up"), (campaign.GetProperty("id").GetString(), campaign.GetProperty("state").GetString()));
        Assert.Contains("Started cmp_0001 for gta-pregnancy-early-years", result.Error);
        Assert.Contains("Step 1 of 300, Mississauga · ", result.Error);
    }

    [Fact]
    public void A_finished_plan_ends_the_campaign_with_Plan_complete()
    {
        var result = CliRunner.Run(home, "campaign", "start", Profile, "--for", "2d");

        Assert.Contains("cmp_0001 ended: Plan complete. 300 of 300 steps, 300 candidates found, 300 approved by rule", result.Output);
        Assert.Contains("keep running on their schedules", result.Output);
        var status = Status();
        Assert.Equal(("Ended: Plan complete", 300, 300), (status.GetProperty("state").GetString(), status.GetProperty("stepsDone").GetInt32(), status.GetProperty("candidatesFound").GetInt32()));
    }

    [Fact]
    public void A_campaign_whose_time_is_up_ends_at_its_next_checkpoint()
    {
        Steps.OnStep = _ => home.Clock.Advance(TimeSpan.FromMinutes(30));

        var result = CliRunner.Run(home, "campaign", "start", Profile, "--for", "1h");

        Assert.Contains("cmp_0001 ended: Time is up. 2 of 300 steps", result.Output);
        Assert.Equal(2, Steps.Ran.Count);
    }

    [Theory]
    [InlineData("59m")]
    [InlineData("31d")]
    public void A_duration_outside_1_hour_to_30_days_is_refused(string duration)
    {
        var result = CliRunner.Run(home, "campaign", "start", Profile, "--for", duration);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("A campaign runs for at least 1 hour and at most 30 days.", result.Error);
        Assert.Empty(Steps.Ran);
    }

    [Fact]
    public async Task A_campaign_stops_within_30_seconds_at_a_checkpoint_with_its_state_saved()
    {
        Steps.HoldAt = 3;
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile));
        await Steps.Holding.Task.WaitAsync(Patience);

        var stop = CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        Assert.Contains("cmp_0001 stops at its next checkpoint, within 30 seconds, with its progress saved.", stop.Output);
        Assert.Equal("Stopping", Status().GetProperty("state").GetString());
        home.Clock.Advance(RunCampaignHandler.CheckEvery);
        var result = await running.WaitAsync(Patience);

        Assert.True(RunCampaignHandler.CheckEvery <= TimeSpan.FromSeconds(30));
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("cmp_0001 stopped at a checkpoint after 3 of 300 steps. Resume it with: fonti campaign resume cmp_0001", result.Output);
        var status = Status();
        Assert.Equal(("Stopped", 3, 3), (status.GetProperty("state").GetString(), status.GetProperty("stepsDone").GetInt32(), status.GetProperty("candidatesFound").GetInt32()));
    }

    [Fact]
    public async Task A_stopped_campaign_resumes_from_its_checkpoint_and_repeats_no_finished_step()
    {
        Steps.HoldAt = 3;
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile));
        await Steps.Holding.Task.WaitAsync(Patience);
        CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        home.Clock.Advance(RunCampaignHandler.CheckEvery);
        await running.WaitAsync(Patience);

        var result = CliRunner.Run(home, "campaign", "resume", "cmp_0001");

        Assert.Contains("Resumed cmp_0001 at step 4 of 300", result.Output);
        Assert.Contains("ended: Plan complete. 300 of 300 steps, 300 candidates found", result.Output);
        Assert.Equal(301, Steps.Ran.Count);
        Assert.Equal(Steps.Ran[3], Steps.Ran[4]);
        Assert.Equal(300, Steps.Ran.Distinct().Count());
    }

    [Fact]
    public void After_a_crash_it_resumes_from_its_checkpoint_and_repeats_no_finished_step()
    {
        Steps.CrashAt = 2;
        Assert.Throws<InvalidOperationException>(() => CliRunner.Run(home, "campaign", "start", Profile));
        home.Clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(("Interrupted", 2), (Status().GetProperty("state").GetString(), Status().GetProperty("stepsDone").GetInt32()));
        Assert.Contains("Nothing is running it. Resume it with: fonti campaign resume cmp_0001", CliRunner.Run(home, "campaign", "status", "cmp_0001").Output);
        Steps.CrashAt = null;

        var result = CliRunner.Run(home, "campaign", "resume", "cmp_0001");

        Assert.Contains("Resumed cmp_0001 at step 3 of 300", result.Output);
        Assert.Contains("ended: Plan complete. 300 of 300 steps, 300 candidates found", result.Output);
        Assert.Equal(Steps.Ran[2], Steps.Ran[3]);
        Assert.Equal(Steps.Ran.Count - 1, Steps.Ran.Distinct().Count());
    }

    [Fact]
    public void An_interrupted_campaign_stops_at_once()
    {
        Steps.CrashAt = 0;
        Assert.Throws<InvalidOperationException>(() => CliRunner.Run(home, "campaign", "start", Profile));
        home.Clock.Advance(TimeSpan.FromMinutes(3));

        var result = CliRunner.Run(home, "campaign", "stop", "cmp_0001");

        Assert.Contains("cmp_0001 is stopped. Resume it with: fonti campaign resume cmp_0001", result.Output);
        Assert.Equal("Stopped", Status().GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_second_campaign_for_the_same_profile_is_refused()
    {
        Steps.HoldAt = 0;
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile));
        await Steps.Holding.Task.WaitAsync(Patience);

        var second = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Equal(2, second.ExitCode);
        Assert.Contains("A campaign for this profile is already running. It is cmp_0001.", second.Error);
        Assert.Contains("cmp_0001 is already running.", CliRunner.Run(home, "campaign", "resume", "cmp_0001").Error);
        CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        home.Clock.Advance(RunCampaignHandler.CheckEvery);
        await running.WaitAsync(Patience);
    }

    [Fact]
    public async Task Ctrl_C_stops_the_campaign_at_a_checkpoint()
    {
        Steps.HoldAt = 1;
        using var ctrlC = new CancellationTokenSource();
        var running = Task.Run(() => CliRunner.Run(home, ctrlC.Token, "campaign", "start", Profile));
        await Steps.Holding.Task.WaitAsync(Patience);

        await ctrlC.CancelAsync();
        var result = await running.WaitAsync(Patience);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(("Stopped", 1), (Status().GetProperty("state").GetString(), Status().GetProperty("stepsDone").GetInt32()));
    }

    [Fact]
    public void A_finished_campaign_cannot_be_resumed_or_stopped()
    {
        CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Contains("cmp_0001 has ended: Plan complete.", CliRunner.Run(home, "campaign", "resume", "cmp_0001").Error);
        Assert.Contains("cmp_0001 has already ended: Plan complete.", CliRunner.Run(home, "campaign", "stop", "cmp_0001").Output);
        Assert.Equal(0, CliRunner.Run(home, "campaign", "start", Profile).ExitCode);
    }

    [Fact]
    public void Status_lists_each_campaign_with_its_progress()
    {
        Assert.Contains("No campaign has run.", CliRunner.Run(home, "campaign", "status").Output);
        Steps.Outcome = _ => new StepOutcome(CandidatesFound: 2, ApprovedByRule: 1, AwaitingReview: 1);
        CliRunner.Run(home, "campaign", "start", Profile);

        var list = CliRunner.Run(home, "campaign", "status").Output;
        var one = CliRunner.Run(home, "campaign", "status", "cmp_0001").Output;

        Assert.Contains("cmp_0001", list);
        Assert.Contains("300 of 300", list);
        Assert.Contains("600 found, 300 approved by rule, 300 awaiting review", one);
        Assert.Contains("0 run, 0 events written", one);
        Assert.Contains("No campaign with that ID.", CliRunner.Run(home, "campaign", "status", "cmp_0009").Error);
    }

    [Fact]
    public void A_failed_step_is_recorded_and_the_campaign_carries_on()
    {
        Steps.Outcome = step => step.Municipality == "Toronto" ? new StepOutcome(Failure: "The search service is down.") : new StepOutcome(CandidatesFound: 1);

        var result = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Contains("failed: The search service is down.", result.Output);
        Assert.Contains("ended: Plan complete", result.Output);
        Assert.Equal(12, Status().GetProperty("stepsFailed").GetInt32());
    }

    [Fact]
    public void A_campaign_that_is_not_set_up_stops_at_its_first_step_instead_of_failing_every_step()
    {
        Steps.OnStep = _ => throw new Fonti.Application.SetupException("The Claude Code agent is not running.");

        var result = CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("The Claude Code agent is not running.", result.Error);
        Assert.Single(Steps.Ran);
        Assert.Equal(("Stopped", 0), (Status().GetProperty("state").GetString(), Status().GetProperty("stepsDone").GetInt32()));
    }

    private JsonElement Status() => JsonDocument.Parse(CliRunner.Run(home, "campaign", "status", "cmp_0001", "--json").Output).RootElement;
}
