// Acceptance Test
// Traces to: L2-020, L2-042, L2-049
// Description: an item becomes an event in Oggio's format with only what the source states, a stable
// external ID, the profile's time zone where the source gives no offset, and no value that breaks
// Oggio's rules.

using System.Security.Cryptography;
using System.Text;
using Fonti.Domain.Events;
using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Events;

public class OggioEventTests
{
    private static readonly Uri Listing = new("https://library.example/events");

    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    [Fact]
    public void The_external_ID_comes_from_the_source_and_the_key()
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("event-17")))[..16];

        Assert.Equal($"fonti:src_0001:{hash}", Map(new SourceItem("event-17")).ExternalId);
        Assert.Equal(Map(new SourceItem("event-17")).ExternalId, Map(new SourceItem("event-17") { Title = "Renamed" }).ExternalId);
    }

    [Theory]
    [InlineData("2026-12-19T10:30:00", "2026-12-19T10:30:00-05:00")]
    [InlineData("2026-07-04T10:30:00", "2026-07-04T10:30:00-04:00")]
    [InlineData("2026-12-19T15:30:00+00:00", "2026-12-19T15:30:00+00:00")]
    public void Times_without_an_offset_take_Toronto_s_offset_on_that_date(string start, string written) =>
        Assert.Equal(written, Map(new SourceItem("1") { Start = start }).Start);

    [Fact]
    public void What_the_source_does_not_state_is_left_out()
    {
        var written = Map(new SourceItem("1") { Title = "Baby time", Start = "2026-12-19T10:30:00" });

        Assert.Equal((null, null, null, null, null, null), (written.End, written.Venue, written.Organiser, written.AgeMin, written.Price, written.Image));
    }

    [Theory]
    [InlineData("Free", 0.0)]
    [InlineData("Free admission", 0.0)]
    [InlineData("No cost", 0.0)]
    [InlineData("$12", 12.0)]
    [InlineData("CA$12.50", 12.5)]
    [InlineData("12.50", 12.5)]
    [InlineData("$10 - $15", null)]
    [InlineData("Sliding scale", null)]
    [InlineData("$5 for members, $8 for others", null)]
    [InlineData("Pay what you can", null)]
    public void Only_a_single_stated_price_is_written(string price, double? written) =>
        Assert.Equal(written is null ? null : (decimal)written, Map(new SourceItem("1") { Price = price }).Price);

    [Theory]
    [InlineData("0-12 months", 0, 1)]
    [InlineData("0 to 24 months", 0, 2)]
    [InlineData("18 months to 3 years", 1, 3)]
    [InlineData("Ages 4+", 4, 99)]
    [InlineData("4 and up", 4, 99)]
    [InlineData("Under 3", 0, 2)]
    [InlineData("2 years", 2, 2)]
    [InlineData("Ages 2-5", 2, 5)]
    public void Stated_ages_are_written_in_whole_years(string ages, int min, int max)
    {
        var written = Map(new SourceItem("1") { Ages = ages });

        Assert.Equal((min, max), (written.AgeMin, written.AgeMax));
    }

    [Theory]
    [InlineData("Prenatal")]
    [InlineData("All ages")]
    [InlineData("Families")]
    public void Ages_that_are_not_stated_as_numbers_are_left_out(string ages) =>
        Assert.Null(Map(new SourceItem("1") { Ages = ages }).AgeMin);

    [Fact]
    public void The_event_s_page_is_its_URL_and_the_listing_otherwise()
    {
        Assert.Equal("https://library.example/e/1", Map(new SourceItem("1") { Url = new Uri("https://library.example/e/1") }).Url);
        Assert.Equal(Listing.AbsoluteUri, Map(new SourceItem("1")).Url);
    }

    [Fact]
    public void The_category_and_area_are_written_as_placed()
    {
        var written = Map(new SourceItem("1") { Venue = "Ajax Public Library" }, new Placement("Drop-ins and play", "Ajax"));

        Assert.Equal(("Drop-ins and play", "Ajax", "Ajax Public Library"), (written.Category, written.Area, written.Venue));
    }

    [Fact]
    public void An_online_event_is_written_as_online()
    {
        var written = Map(new SourceItem("1") { Venue = "Zoom" }, new Placement("Postpartum and parent support", Placement.Online));

        Assert.Equal(("Online", "Online"), (written.Venue, written.Area));
    }

    [Theory]
    [InlineData("title", "is longer than 120 characters")]
    [InlineData("end", "is not after start")]
    [InlineData("image", "is not an HTTPS address")]
    [InlineData("start", "has a date but no time")]
    public void A_value_that_breaks_Oggio_s_rules_is_left_out_with_a_note(string field, string rule)
    {
        var item = new SourceItem("ev-1")
        {
            Title = field == "title" ? new string('a', 121) : "Baby time",
            Start = field == "start" ? "2026-12-19" : "2026-12-19T10:30:00",
            End = field == "end" ? "2026-12-19T09:00:00" : null,
            Image = field == "image" ? new Uri("http://library.example/a.jpg") : null,
        };

        var mapped = OggioEventMapper.Map(item, "src_0001", Listing, Toronto, Placement.Unplaced);

        Assert.Equal([$"ev-1: {field} {rule}, so it was left out."], mapped.Notes);
        Assert.Null(field switch
        {
            "title" => mapped.Event.Title,
            "end" => mapped.Event.End,
            "image" => mapped.Event.Image,
            _ => mapped.Event.Start,
        });
    }

    [Fact]
    public void A_page_address_that_is_not_HTTPS_falls_back_to_the_listing() =>
        Assert.Equal(Listing.AbsoluteUri, Map(new SourceItem("1") { Url = new Uri("http://library.example/e/1") }).Url);

    [Fact]
    public void A_title_is_trimmed_but_never_shortened() =>
        Assert.Equal("Baby time", Map(new SourceItem("1") { Title = "  Baby time " }).Title);

    private static OggioEvent Map(SourceItem item, Placement? placement = null) =>
        OggioEventMapper.Map(item, "src_0001", Listing, Toronto, placement ?? Placement.Unplaced).Event;
}
