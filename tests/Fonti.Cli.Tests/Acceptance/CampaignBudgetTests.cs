// Acceptance Test
// Traces to: L2-046
// Description: a campaign makes at most its requests and uses at most its tokens in a local day. When
// either runs out it waits for the next local day, shown as "Waiting for tomorrow's budget", and the
// step it cut short runs again then.

using System.Text.Json;
using Fonti.Domain.Campaigns;
using Fonti.Testing;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class CampaignBudgetTests : IDisposable
{
    private const string Profile = "gta-pregnancy-early-years";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // The clock starts at 10:00 in Toronto, so the next local day starts 14 hours later.
    private static readonly DateTimeOffset Midnight = new(2026, 12, 19, 0, 0, 0, TimeSpan.FromHours(-5));

    // A waiting campaign saves a check-in every 5 seconds. A test that waits for midnight starts at 23:00,
    // so that it makes 720 of them and not 10,000.
    private static readonly TimeSpan UntilLateEvening = TimeSpan.FromHours(13);

    private readonly TemporaryHome home = new() { Steps = new FakeCampaignSteps() };

    public CampaignBudgetTests() => CliRunner.Run(home, "config", "set", "contact", "https://fonti.example");

    public void Dispose() => home.Dispose();

    private FakeCampaignSteps Steps => home.Steps!;

    [Fact]
    public async Task At_the_day_s_request_budget_the_campaign_waits_for_tomorrow_and_then_carries_on()
    {
        Steps.RequestsPerStep = 10;
        home.Clock.Advance(UntilLateEvening);
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile, "--max-requests-per-day", "25"));
        await home.Clock.TimerSetAtLeast(TimeSpan.FromHours(1)).WaitAsync(Patience);

        var waiting = Status();
        Assert.Equal(Campaign.WaitingForBudget, waiting.GetProperty("state").GetString());
        Assert.Equal(Midnight, waiting.GetProperty("waitingUntil").GetDateTimeOffset());
        Assert.Equal((2, 25), (waiting.GetProperty("stepsDone").GetInt32(), waiting.GetProperty("requestsToday").GetInt32()));
        Assert.Contains("Waiting for tomorrow's budget", CliRunner.Run(home, "campaign", "status").Output);

        Steps.RequestsPerStep = 0;
        home.Clock.Advance(Midnight - home.Clock.GetUtcNow());
        var result = await running.WaitAsync(Patience);

        Assert.Contains("Waiting for tomorrow's budget: 25 of 25 requests and 0 of 2,000,000 tokens used today.", result.Output);
        Assert.Contains("cmp_0001 ended: Plan complete. 300 of 300 steps", result.Output);
        Assert.Equal(Steps.Ran[2], Steps.Ran[3]);
        Assert.Equal(301, Steps.Ran.Count);
        Assert.Equal("2026-12-19", Status().GetProperty("budgetDay").GetString());
    }

    [Fact]
    public async Task At_the_day_s_token_budget_the_campaign_waits_and_can_still_be_stopped()
    {
        CliRunner.Run(home, "config", "set", "max-tokens-per-day", "1000");
        Steps.TokensPerStep = 600;
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile));
        await home.Clock.TimerSetAtLeast(TimeSpan.FromHours(1)).WaitAsync(Patience);

        var waiting = Status();
        Assert.Equal((Campaign.WaitingForBudget, 2, 1200L), (waiting.GetProperty("state").GetString(), waiting.GetProperty("stepsDone").GetInt32(), waiting.GetProperty("tokensToday").GetInt64()));
        CliRunner.Run(home, "campaign", "stop", "cmp_0001");
        home.Clock.Advance(TimeSpan.FromSeconds(5));
        var result = await running.WaitAsync(Patience);

        Assert.Contains("cmp_0001 stopped at a checkpoint after 2 of 300 steps.", result.Output);
        Assert.Equal("Stopped", Status().GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_campaign_whose_time_runs_out_while_it_waits_ends()
    {
        Steps.RequestsPerStep = 10;
        var running = Task.Run(() => CliRunner.Run(home, "campaign", "start", Profile, "--for", "2h", "--max-requests-per-day", "10"));
        await home.Clock.TimerSetAtLeast(TimeSpan.FromHours(1)).WaitAsync(Patience);

        home.Clock.Advance(TimeSpan.FromHours(2));
        var result = await running.WaitAsync(Patience);

        Assert.Contains("cmp_0001 ended: Time is up. 1 of 300 steps", result.Output);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100001")]
    public void More_than_100000_requests_a_day_is_refused(string most)
    {
        var result = CliRunner.Run(home, "campaign", "start", Profile, "--max-requests-per-day", most);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("The most requests a day must be from 1 to 100,000.", result.Error);
    }

    [Fact]
    public void The_lower_of_the_profile_s_and_the_settings_daily_limits_is_the_default()
    {
        CliRunner.Run(home, "config", "set", "max-requests-per-day", "5000");

        CliRunner.Run(home, "campaign", "start", Profile);

        Assert.Equal((5000, 2_000_000L), (Status().GetProperty("maxRequestsPerDay").GetInt32(), Status().GetProperty("maxTokensPerDay").GetInt64()));
    }

    private JsonElement Status() => JsonDocument.Parse(CliRunner.Run(home, "campaign", "status", "cmp_0001", "--json").Output).RootElement;
}
