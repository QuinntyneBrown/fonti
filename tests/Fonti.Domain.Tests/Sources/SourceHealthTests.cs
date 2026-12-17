// Acceptance Test
// Traces to: L2-035
// Description: only a complete run with no items after 3 complete runs with items, a run that cannot
// read more than a tenth of its entries, or 3 failures in a row mark a source.

using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Sources;

public class SourceHealthTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_run_that_was_not_complete_with_no_items_is_not_an_empty_run()
    {
        var source = WithGoodRuns(3);

        source.Ran(new JobRun(Noon, Succeeded: true, Items: 0, Complete: false));

        Assert.False(source.NeedsAttention);
        Assert.Equal(3, source.RunsWithItemsInARow);
    }

    [Fact]
    public void A_success_between_failures_starts_the_count_again()
    {
        var source = new Source("Events", new Uri("https://library.example/events.rss"), SourceType.Rss);

        source.Ran(new JobRun(Noon, Succeeded: false));
        source.Ran(new JobRun(Noon, Succeeded: false));
        source.Ran(new JobRun(Noon, Succeeded: true, Items: 2, Complete: true));
        source.Ran(new JobRun(Noon, Succeeded: false));
        source.Ran(new JobRun(Noon, Succeeded: false));

        Assert.False(source.NeedsAttention);
    }

    [Theory]
    [InlineData(9, 1, null)]
    [InlineData(8, 2, 20)]
    [InlineData(2, 1, 33)]
    public void The_unreadable_share_is_counted_over_every_entry(int items, int unreadable, int? share) =>
        Assert.Equal(share, SourceHealth.UnreadableShare(new JobRun(Noon, true, items, unreadable, Complete: true)));

    [Fact]
    public void The_first_reason_is_kept_until_the_source_is_cleared()
    {
        var source = WithGoodRuns(3);
        source.Ran(new JobRun(Noon, Succeeded: true, Items: 0, Complete: true));

        source.Ran(new JobRun(Noon.AddHours(1), Succeeded: false, Challenged: true));
        var cleared = source.ClearAttention();

        Assert.True(cleared);
        Assert.False(source.NeedsAttention);
        Assert.False(source.ClearAttention());
    }

    [Fact]
    public void A_source_that_needs_attention_is_never_due()
    {
        var source = WithGoodRuns(0);
        source.Approve(TermsVerdict.Allows, Noon.AddDays(-1));
        source.Schedule(TimeSpan.FromHours(1));
        source.Ran(new JobRun(Noon, Succeeded: false, Challenged: true));

        Assert.False(source.IsDue(Noon.AddDays(1)));
    }

    private static Source WithGoodRuns(int runs)
    {
        var source = new Source("Events", new Uri("https://library.example/events.rss"), SourceType.Rss);
        for (var run = 0; run < runs; run++)
        {
            source.Ran(new JobRun(Noon, Succeeded: true, Items: 2, Complete: true));
        }

        return source;
    }
}
