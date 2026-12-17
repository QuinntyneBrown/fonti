// Acceptance Test
// Traces to: L2-018
// Description: a source runs on an interval of at least 15 minutes, and is due once the interval has
// passed since its last successful run.

using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Sources;

public class ScheduleTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void An_interval_under_15_minutes_is_refused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Approved().Schedule(TimeSpan.FromMinutes(14)));

    [Fact]
    public void A_scheduled_source_that_never_ran_is_due()
    {
        var source = Approved();
        source.Schedule(TimeSpan.FromHours(6));

        Assert.True(source.IsDue(Noon));
    }

    [Fact]
    public void A_source_is_due_once_its_interval_has_passed_since_it_last_succeeded()
    {
        var source = Approved();
        source.Schedule(TimeSpan.FromHours(6));
        source.Ran(new JobRun(Noon, Succeeded: true));

        Assert.False(source.IsDue(Noon.AddHours(5)));
        Assert.True(source.IsDue(Noon.AddHours(6)));
        Assert.Equal(Noon.AddHours(6), source.NextRunAt);
    }

    [Fact]
    public void A_source_that_just_failed_waits_15_minutes_before_it_is_tried_again()
    {
        var source = Approved();
        source.Schedule(TimeSpan.FromHours(6));
        source.Ran(new JobRun(Noon, Succeeded: true));
        source.Ran(new JobRun(Noon.AddHours(6), Succeeded: false));

        Assert.False(source.IsDue(Noon.AddHours(6).AddMinutes(14)));
        Assert.True(source.IsDue(Noon.AddHours(6).AddMinutes(15)));
    }

    [Fact]
    public void A_source_without_an_interval_or_not_approved_is_never_due()
    {
        var unscheduled = Approved();
        var proposed = new Source("Library", new Uri("https://library.example/events.rss"), SourceType.Rss);
        proposed.Schedule(TimeSpan.FromHours(6));

        Assert.False(unscheduled.IsDue(Noon));
        Assert.False(proposed.IsDue(Noon));
    }

    [Fact]
    public void A_schedule_can_be_removed()
    {
        var source = Approved();
        source.Schedule(TimeSpan.FromHours(6));
        source.Schedule(null);

        Assert.Equal((null, null), (source.Every, source.NextRunAt));
    }

    private static Source Approved()
    {
        var source = new Source("Library", new Uri("https://library.example/events.rss"), SourceType.Rss);
        source.Approve(TermsVerdict.Allows, Noon.AddDays(-1));
        return source;
    }
}
