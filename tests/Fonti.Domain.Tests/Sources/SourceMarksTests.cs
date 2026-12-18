// Acceptance Test
// Traces to: L2-063, L2-072, L2-074
// Description: the owner's favourite, rating, tags, note, visibility and troubleshooting flag are
// kept by their rules, restored for undo, and a success after failures records the recovery.

using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Sources;

public class SourceMarksTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Tags_are_kept_once_as_written_and_trimmed_whatever_their_capitals()
    {
        var source = Feed();

        Assert.Null(source.Tag("  Library  Drop-ins "));
        Assert.Null(source.Tag("library drop-ins"));

        Assert.Null(source.Tag("Prenatal classes at hospitals and birth centres in Peel 2027"));

        Assert.Equal(["Library Drop-ins", "Prenatal classes at hospitals and birth centres in Peel 2027"], source.Tags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("kids!")]
    [InlineData("a tag that goes on and on for one more than sixty letters in all")]
    public void A_tag_outside_the_rule_is_refused(string tag)
    {
        var source = Feed();

        Assert.Equal(Source.TagRule, source.Tag(tag));
        Assert.Empty(source.Tags);
    }

    [Fact]
    public void A_source_has_at_most_20_tags()
    {
        var source = Feed();
        for (var i = 0; i < 20; i++)
        {
            Assert.Null(source.Tag($"tag {i}"));
        }

        Assert.Equal("A source can have at most 20 tags.", source.Tag("one more"));
        Assert.Null(source.Untag("tag 0"));
        Assert.Null(source.Tag("one more"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void A_rating_is_from_1_to_5(int stars)
    {
        var source = Feed();

        Assert.Equal("Rate it from 1 to 5 stars.", source.Rate(stars));
        Assert.Null(source.Rate(4));
        Assert.Equal(4, source.Rating);
        Assert.Null(source.Rate(null));
        Assert.Null(source.Rating);
    }

    [Fact]
    public void A_note_is_kept_with_when_it_changed_up_to_2000_characters()
    {
        var source = Feed();

        Assert.Equal("Keep the note to 2,000 characters.", source.WriteNote(new string('a', 2001), Noon));
        Assert.Null(source.WriteNote("Ask the branch for a JSON feed", Noon));

        Assert.Equal(("Ask the branch for a JSON feed", Noon), (source.Note, source.NoteChangedAt));
        Assert.Null(source.WriteNote("  ", Noon.AddHours(1)));
        Assert.Null(source.Note);
    }

    [Fact]
    public void Every_source_starts_with_an_unknown_visibility()
    {
        var source = Feed();

        Assert.Equal(Visibility.Unknown, source.Visibility);
        source.SetVisibility(Visibility.Private);
        Assert.Equal(Visibility.Private, source.Visibility);
    }

    [Fact]
    public void A_score_set_by_the_owner_needs_a_reason_and_a_score_from_0_to_100()
    {
        var source = Feed();

        Assert.Equal("Give a score from 0 to 100.", source.SetScore(101, "Great"));
        Assert.Equal("Give a reason of 1 to 200 characters.", source.SetScore(80, " "));
        Assert.Null(source.SetScore(80, "Best feed in Peel"));

        Assert.Equal((80, "Best feed in Peel"), (source.ScoreSetTo, source.ScoreReason));
        Assert.Null(source.SetScore(null, null));
        Assert.Null(source.ScoreSetTo);
    }

    [Fact]
    public void Flagging_logs_the_note_and_the_log_stays_when_it_is_cleared()
    {
        var source = Feed();

        source.Flag("Times are in the wrong zone", Noon);
        source.LogTry("Changed the time zone mapping", Noon.AddHours(1));
        source.Unflag();

        Assert.False(source.Troubleshooting);
        Assert.Equal(["Changed the time zone mapping", "Times are in the wrong zone"], source.TroubleshootingLog.Select(e => e.Text));
    }

    [Fact]
    public void Marking_fixed_clears_the_flag_and_the_attention_and_logs_it()
    {
        var source = Feed();
        for (var i = 0; i < 3; i++)
        {
            source.Ran(new JobRun(Noon, Succeeded: false));
        }

        source.Flag(null, Noon);
        source.Snooze(Noon.AddDays(2));
        source.MarkFixed(Noon.AddHours(2));

        Assert.False(source.NeedsAttention);
        Assert.False(source.Troubleshooting);
        Assert.Null(source.SnoozedUntil);
        Assert.Equal("Marked fixed", source.TroubleshootingLog[0].Text);
    }

    [Fact]
    public void A_success_after_failures_records_the_recovery()
    {
        var source = Feed();

        source.Ran(new JobRun(Noon, Succeeded: false));
        source.Ran(new JobRun(Noon.AddHours(1), Succeeded: true, Items: 3, Complete: true));

        Assert.Equal(Noon.AddHours(1), source.RecoveredAt);
    }

    [Fact]
    public void Marks_taken_before_a_change_put_it_back()
    {
        var source = Feed();
        source.Tag("library");
        var before = source.Marks;

        source.MarkFavourite(true);
        source.Tag("peel");
        source.SetVisibility(Visibility.Public);
        source.Flag(null, Noon);
        source.Restore(before);

        Assert.Equal(before, source.Marks);
        Assert.Equal(["library"], source.Tags);
        Assert.False(source.Favourite);
    }

    [Fact]
    public void Undoing_one_mark_leaves_the_others_as_they_are()
    {
        var source = Feed();
        var before = source.Marks;

        source.Tag("library");
        source.MarkFavourite(true);
        source.Restore(before, MarkField.Tags);

        Assert.Empty(source.Tags);
        Assert.True(source.Favourite);
    }

    private static Source Feed() => new("Events", new Uri("https://library.example/events.rss"), SourceType.Rss);
}
