// Acceptance Test
// Traces to: L2-064
// Description: the quality score is 40% reliability, 25% yield, 20% freshness and 15% completeness
// over 30 days of job runs, and a source with no finished run has none.

using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Sources;

public class QualityScoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_source_with_no_finished_run_is_not_scored()
    {
        Assert.Null(QualityScore.From(new RunStats(0, 0, 0, 0, 0, null), Now));
    }

    [Fact]
    public void A_perfect_source_scores_100()
    {
        var score = QualityScore.From(new RunStats(Finished: 10, Worked: 10, Read: 200, Written: 200, WithEvents: 10, LastWroteAt: Now.AddDays(-1)), Now)!;

        Assert.Equal((100, 100, 100, 100, 100), (score.Total, score.Reliability, score.Yield, score.Freshness, score.Completeness));
    }

    [Fact]
    public void Each_part_counts_by_its_weight()
    {
        // 8 of 10 worked (80), 10 events a working run (50), last wrote 18.5 days ago (50), 80 of 100 items written (80).
        var stats = new RunStats(Finished: 10, Worked: 8, Read: 100, Written: 80, WithEvents: 8, LastWroteAt: Now.AddDays(-18.5));

        var score = QualityScore.From(stats, Now)!;

        Assert.Equal((80, 50, 50, 80), (score.Reliability, score.Yield, score.Freshness, score.Completeness));
        Assert.Equal(67, score.Total); // 32 + 12.5 + 10 + 12 = 66.5, rounded half up
    }

    [Fact]
    public void A_source_that_never_wrote_an_event_scores_only_on_reliability()
    {
        var score = QualityScore.From(new RunStats(Finished: 4, Worked: 4, Read: 0, Written: 0, WithEvents: 0, LastWroteAt: null), Now)!;

        Assert.Equal((40, 0, 0, 0), (score.Total, score.Yield, score.Freshness, score.Completeness));
    }
}
