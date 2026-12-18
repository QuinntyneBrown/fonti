// Acceptance Test
// Traces to: L2-044
// Description: a campaign's time counts only while it runs, it lasts from 1 hour to 30 days, and a
// running campaign that stops checking in was interrupted.

using Fonti.Domain.Campaigns;

namespace Fonti.Domain.Tests.Campaigns;

public class CampaignTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private static readonly CampaignStep[] Plan =
    [
        new("Mississauga", "prenatal", "Public health units", "prenatal classes Mississauga"),
        new("Toronto", "prenatal", "Public health units", "prenatal classes Toronto"),
    ];

    [Fact]
    public void Time_stopped_does_not_count_against_the_duration()
    {
        var campaign = new Campaign("gta", Plan, TimeSpan.FromHours(2), Noon, 20_000, 2_000_000);
        campaign.Checkpoint(new StepOutcome(), Noon.AddMinutes(30));
        campaign.CheckIn(Noon.AddMinutes(40));
        campaign.Stop(Noon.AddMinutes(40));

        campaign.Resume(Noon.AddDays(1));
        campaign.CheckIn(Noon.AddDays(1).AddMinutes(20));

        Assert.Equal(TimeSpan.FromMinutes(60), campaign.TimeLeft);
    }

    [Fact]
    public void A_running_campaign_that_stops_checking_in_was_interrupted()
    {
        var campaign = new Campaign("gta", Plan, TimeSpan.FromHours(2), Noon, 20_000, 2_000_000);

        Assert.False(campaign.IsInterrupted(Noon.AddMinutes(2)));
        Assert.True(campaign.IsInterrupted(Noon.AddMinutes(3)));
    }

    [Theory]
    [InlineData(59)]
    [InlineData(30 * 24 * 60 + 1)]
    public void A_campaign_lasts_from_1_hour_to_30_days(int minutes) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Campaign("gta", Plan, TimeSpan.FromMinutes(minutes), Noon, 20_000, 2_000_000));

    [Fact]
    public void Each_checkpoint_adds_its_step_and_what_it_found()
    {
        var campaign = new Campaign("gta", Plan, TimeSpan.FromHours(2), Noon, 20_000, 2_000_000);

        campaign.Checkpoint(new StepOutcome(CandidatesFound: 3, ApprovedByRule: 1, AwaitingReview: 2), Noon.AddMinutes(1));
        campaign.Checkpoint(new StepOutcome(Failure: "Down"), Noon.AddMinutes(2));

        Assert.Equal((2, 1, 3, 1, 2), (campaign.StepsDone, campaign.StepsFailed, campaign.CandidatesFound, campaign.ApprovedByRule, campaign.AwaitingReview));
        Assert.Null(campaign.NextStep);
    }
}
