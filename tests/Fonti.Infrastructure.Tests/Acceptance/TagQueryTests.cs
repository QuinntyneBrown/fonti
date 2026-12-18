// Acceptance Test
// Traces to: L2-081, L2-079, L2-060
// Description: a search by tag written as a query finds the records the pills find and those they
// cannot: tags with all and any, not before and before or, parentheses, and kind, title and status
// with is, is not and contains. The text and the record types narrow its result before it is
// paged. A query that cannot be read is refused with what is wrong and where, and whatever is
// written in it is only ever a value to compare.

using Fonti.Application;
using Fonti.Application.Profiles;
using Fonti.Application.Tags;
using Fonti.Domain.Profiles;
using Fonti.Domain.Sources;
using Fonti.Domain.Tags;
using Fonti.Infrastructure.Catalog;
using Fonti.Testing;

namespace Fonti.Infrastructure.Tests.Acceptance;

public sealed class TagQueryTests
{
    private const string Example = """tags has all ("Prenatal", "Toronto") and (kind = source or status = failed)""";

    private readonly FakeCatalog catalog = new();
    private readonly MovableClock clock = new();
    private readonly TagSearch search;

    public TagQueryTests()
    {
        search = new TagSearch(new CatalogRecordFinder(catalog), new UnreadProfile());
        DesignCatalog.Seed(catalog, clock.GetUtcNow());
    }

    [Fact]
    public async Task The_design_example_finds_two_sources_and_the_failed_job_and_the_job_alone_without_sources()
    {
        var found = await FindAsync(Example);
        var withoutSources = await FindAsync(Example, kinds: "job,campaign");

        Assert.Equal((2, 1, 0, 3), Counts(found));
        Assert.Equal(["src_0002", "src_0001", "run_0002"], Ids(found));
        // Sources still counts its two: the record types narrow what is listed, not what matches.
        Assert.Equal((2, 1, 0, 1), Counts(withoutSources));
        Assert.Equal(["run_0002"], Ids(withoutSources));
    }

    [Theory]
    [InlineData("""tags has all ("Prenatal", "Toronto")""", "tag_0001,tag_0002", null, null)]
    [InlineData("""tags has all ("Prenatal", "Toronto") and not tags has "Online" """, "tag_0001,tag_0002", "tag_0009", null)]
    [InlineData("""tags has any ("Prenatal", "Toronto") and not tags has "Online" """, "tag_0001,tag_0002", "tag_0009", "any")]
    [InlineData("""tags has "Free" and not tags has "Toronto" and not tags has "Peel" """, "tag_0006", "tag_0002,tag_0011", null)]
    [InlineData("""not tags has "Online" """, null, "tag_0009", null)]
    [InlineData("", null, null, null)]
    [InlineData("   ", null, null, null)]
    public async Task The_query_of_a_pill_search_finds_the_same_records_and_totals(string query, string? has, string? not, string? match)
    {
        var typed = await FindAsync(query);
        var chosen = await search.FindAsync(new TagSearchRequest(has, not, match, null, null, 1), default);

        Assert.Equal(Counts(chosen), Counts(typed));
        Assert.Equal(Ids(chosen), Ids(typed));
    }

    [Fact]
    public async Task Not_binds_before_and_and_and_before_or_whatever_the_capitals_and_parentheses_change_the_order()
    {
        // Everything with Peel, and what has Online without Prenatal.
        string[] loose = ["src_0005", "src_0006", "src_0004", "run_0004", "cmp_0003", "cmp_0002"];

        Assert.Equal(loose, Ids(await FindAsync("""tags has "Peel" or tags has "Online" and not tags has "Prenatal" """)));
        Assert.Equal(loose, Ids(await FindAsync("""TAGS HAS "peel" OR Tags Has "ONLINE" AnD nOt tags has prenatal""")));
        Assert.Equal(["src_0005", "src_0006", "cmp_0003", "cmp_0002"], Ids(await FindAsync("""(tags has "Peel" or tags has "Online") and not tags has "Prenatal" """)));
        Assert.Equal(["src_0005", "cmp_0003"], Ids(await FindAsync("""tags has ANY ("drop-ins", "TWINS") and not not tags has "PEEL" """)));
        // A tag that nothing holds is still a tag: it finds nothing and is not refused.
        Assert.Equal((0, 0, 0, 0), Counts(await FindAsync("""tags has "for  fathers" """)));
        // A quoted word of the language is a value.
        Assert.Equal("No tag called “and”", (await RefusedAsync("""tags has "and" """)).Message);
    }

    [Fact]
    public async Task Kind_takes_is_is_not_and_contains()
    {
        Assert.Equal((0, 4, 0, 4), Counts(await FindAsync("kind = job")));
        Assert.Equal((7, 0, 0, 7), Counts(await FindAsync("KIND = Sources")));
        Assert.Equal((7, 0, 3, 10), Counts(await FindAsync("kind != \"job\"")));
        // "o" is in source and in job.
        Assert.Equal((7, 4, 0, 11), Counts(await FindAsync("kind ~ o")));
        Assert.Equal((0, 4, 3, 7), Counts(await FindAsync("not kind = source")));
        Assert.Equal(["run_0002", "run_0001", "cmp_0001"], Ids(await FindAsync("""(kind = job or kind = campaign) and tags has all (Prenatal, Toronto)""")));
    }

    [Fact]
    public async Task Title_takes_is_is_not_and_contains_whatever_its_capitals_and_a_job_and_a_campaign_have_the_titles_they_show()
    {
        using (var change = catalog.CreateDbContext())
        {
            change.Add(new Source("""Say "hi" 100%_free""", new Uri("https://quotes.example/"), SourceType.Html));
            change.SaveChanges();
        }

        // A job is titled by its source.
        Assert.Equal(["src_0001", "run_0001"], Ids(await FindAsync("""title = "toronto public health" """)));
        Assert.Equal((7, 3, 3, 13), Counts(await FindAsync("""title != "Toronto Public Health" """)));
        Assert.Equal(["src_0002", "src_0004", "run_0004", "run_0002"], Ids(await FindAsync("title ~ PRENATAL")));
        // A campaign is titled by its profile, and by the profile's ID when its file cannot be read.
        Assert.Equal((0, 0, 3, 3), Counts(await FindAsync("""title ~ "early-years" """)));
        Assert.Equal((0, 0, 3, 3), Counts(await FindAsync("""title = "GTA-pregnancy-early-years" """)));
        Assert.Equal(["src_0003", "run_0003", "cmp_0003", "cmp_0002", "cmp_0001"], Ids(await FindAsync("title ~ early")));
        // A quote is written with a backslash before it; % and _ mean themselves. (The catalog of the
        // tests cannot match a backslash in a title, so that was checked by hand against SQLite.)
        Assert.Equal(["src_0008"], Ids(await FindAsync("""title = "Say \"hi\" 100%_free" """)));
        Assert.Equal((0, 0, 0, 0), Counts(await FindAsync("""title = "C:\\events" """)));
        Assert.Equal(["src_0008"], Ids(await FindAsync("""title ~ "%_" """)));
        Assert.Equal((0, 0, 0, 0), Counts(await FindAsync("""title = "%" """)));
    }

    [Fact]
    public async Task Status_takes_is_is_not_and_contains_with_the_statuses_the_rows_show()
    {
        var now = clock.GetUtcNow();
        using (var change = catalog.CreateDbContext())
        {
            change.Sources.Single(s => s.Number == 5).CouldNotSetUp("No adapter fits", now);
            Assert.Null(change.Sources.Single(s => s.Number == 6).Reject("Not about this topic", now));
            change.Campaigns.Single(c => c.Number == 3).RequestStop();
            change.Campaigns.Single(c => c.Number == 2).Stop(now);
            change.SaveChanges();
        }

        Assert.Equal(["run_0002"], Ids(await FindAsync("status = failed")));
        Assert.Equal(["run_0004", "run_0003", "run_0001"], Ids(await FindAsync("status = Succeeded")));
        Assert.Equal(["src_0005"], Ids(await FindAsync("status = needs-attention")));
        Assert.Equal(["src_0005"], Ids(await FindAsync("""status = "Needs attention" """)));
        Assert.Equal(["src_0006"], Ids(await FindAsync("status = rejected")));
        Assert.Equal((5, 0, 0, 5), Counts(await FindAsync("status = proposed")));
        Assert.Equal(["cmp_0001"], Ids(await FindAsync("status = running")));
        // Stopping and stopped both contain "stop".
        Assert.Equal(["cmp_0003", "cmp_0002"], Ids(await FindAsync("status ~ stop")));
        Assert.Equal((2, 4, 3, 9), Counts(await FindAsync("status != proposed")));
        // A status that nothing can have finds nothing, and its opposite everything.
        Assert.Equal((0, 0, 0, 0), Counts(await FindAsync("status = asleep")));
        Assert.Equal((7, 4, 3, 14), Counts(await FindAsync("not status = asleep")));
        Assert.Equal(["src_0005", "cmp_0003", "cmp_0001"], Ids(await FindAsync("""(kind = campaign or title ~ "library" and status ~ attention) and not status = stopped""")));
    }

    [Fact]
    public async Task The_text_and_the_record_types_narrow_a_query_before_it_is_paged()
    {
        using (var change = catalog.CreateDbContext())
        {
            var bulk = new Tag("Bulk", clock.GetUtcNow());
            change.Add(bulk);
            for (var i = 1; i <= 120; i++)
            {
                change.Add(new Source($"Centre {i:000}", new Uri($"https://centre{i}.example/"), SourceType.Rss));
                if (i % 2 == 0)
                {
                    change.Add(new TagAssignment(RecordKind.Source, $"src_{i + 7:0000}", bulk, 0));
                }
            }

            change.SaveChanges();
        }

        var second = await FindAsync("""tags has "bulk" or kind = job""", page: 2);
        var searched = await FindAsync("kind != campaign", search: "peel");
        var narrowed = await FindAsync("""tags has "Bulk" or status = failed""", search: "1", kinds: "source", page: 2);

        // 60 sources by name, then the 4 jobs: the second page has the last ten sources and the jobs.
        Assert.Equal((60, 4, 0, 64), Counts(second));
        Assert.Equal((2, 2, 14), (second.Page, second.Pages, second.Rows.Count));
        Assert.Equal(("Centre 102", "run_0004"), (second.Rows[0].Title, second.Rows[10].Id));
        // Peel is in a title or a tag of two sources and one job, and of a campaign that the query leaves out.
        Assert.Equal((2, 1, 0, 3), Counts(searched));
        // Of the 60 sources, 16 have a 1 in their title: 010 to 018 and 100 to 120. The failed job has none,
        // so the text leaves it out, and a page past the last is the last.
        Assert.Equal((16, 0, 0, 16), Counts(narrowed));
        Assert.Equal((1, 1, 16), (narrowed.Page, narrowed.Pages, narrowed.Rows.Count));
    }

    [Theory]
    [InlineData("""tags has all ("Prenatal", "Toronot") and not""", "No tag called “Toronot”", 27)]
    [InlineData("""tags has "Prenatal" and colour = plum""", "Unknown field “colour”. Use tags, kind, title or status", 25)]
    [InlineData("""kind = job and title ~ "prenatal classes""", "This quote is never closed", 24)]
    [InlineData("title = \"a\\\"", "This quote is never closed", 9)]
    [InlineData("""tags has "Prenatal" and""", "The query ends too early", 24)]
    [InlineData("""tags has "Prenatal" and not  """, "The query ends too early", 28)]
    [InlineData("""tags has "Prenatal" or""", "The query ends too early", 23)]
    [InlineData("(", "The query ends too early", 2)]
    [InlineData("kind =", "Expected a value at the end", 7)]
    [InlineData("kind = )", "Expected a value, found “)”", 8)]
    [InlineData("tags has", "Expected a value at the end", 9)]
    [InlineData("""tags "Free" """, "After tags, write has, has all or has any", 6)]
    [InlineData("""title "x" """, "After title, write =, != or ~", 7)]
    [InlineData("status", "After status, write =, != or ~", 7)]
    [InlineData("kind = topic", "kind is source, job or campaign", 8)]
    [InlineData("""tags has all "Free" """, "Expected “(” to start a list of tags", 14)]
    [InlineData("""tags has all ("Free" """, "Expected “)” to close the list", 21)]
    [InlineData("""tags has any ()""", "Expected a value, found “)”", 15)]
    [InlineData("""tags has any ("Free",)""", "Expected a value, found “)”", 22)]
    [InlineData("(kind = job", "Expected “)” to close this group", 12)]
    [InlineData("kind = job kind = source", "Expected AND or OR before “kind”", 12)]
    [InlineData("kind = job )", "Expected AND or OR before “)”", 12)]
    [InlineData("""kind = job "and" kind = source""", "Expected AND or OR before “and”", 12)]
    [InlineData("""  "Free" """, "Expected a field, found “Free”", 3)]
    [InlineData("= job", "Expected a field, found “=”", 1)]
    [InlineData("kind ! job", "Unexpected “!”", 6)]
    [InlineData("""tags has "Robert'); DROP TABLE Tags;--" """, "No tag called “Robert'); DROP TABLE Tags;--”", 10)]
    public async Task A_query_that_cannot_be_read_says_the_first_thing_wrong_and_where(string query, string message, int position)
    {
        var refused = await RefusedAsync(query);

        Assert.Equal((message, position), (refused.Message, refused.Position));
    }

    [Fact]
    public async Task A_query_is_only_ever_data_and_one_too_long_or_too_deep_is_refused()
    {
        var longest = "kind = job" + new string(' ', 990);
        var deepest = new string('(', 20) + "kind = job" + new string(')', 20);

        // What looks like SQL is a title that no record has; the catalog is as it was.
        Assert.Equal((0, 0, 0, 0), Counts(await FindAsync("""title = "x' OR '1'='1" or title ~ "'; DELETE FROM Sources; --" """)));
        Assert.Equal((7, 4, 3, 14), Counts(await FindAsync("")));
        Assert.Equal((0, 4, 0, 4), Counts(await FindAsync(longest)));
        Assert.Equal((0, 4, 0, 4), Counts(await FindAsync(deepest)));
        Assert.Equal((0, 4, 0, 4), Counts(await FindAsync(string.Concat(Enumerable.Repeat("not ", 20)) + "kind = job")));
        Assert.Equal(("Keep the query to 1,000 characters or fewer.", 1001), await WhyAsync(longest + " "));
        Assert.Equal(("Nest groups and NOT at most 20 deep.", 21), await WhyAsync("(" + deepest + ")"));
        Assert.Equal(("Nest groups and NOT at most 20 deep.", 81), await WhyAsync(string.Concat(Enumerable.Repeat("not ", 21)) + "kind = job"));
    }

    [Fact]
    public async Task With_a_query_the_tags_of_the_pills_are_not_read()
    {
        var found = await search.FindAsync(new TagSearchRequest("tag_0010", "tag_0099", "some", null, null, 1, "kind = job"), default);

        Assert.Equal((0, 4, 0, 4), Counts(found));
    }

    private Task<TaggedPage> FindAsync(string query, string? search = null, string? kinds = null, int page = 1) =>
        this.search.FindAsync(new TagSearchRequest(null, null, null, search, kinds, page, query), default);

    private async Task<QueryException> RefusedAsync(string query) => await Assert.ThrowsAsync<QueryException>(() => FindAsync(query));

    private async Task<(string Message, int Position)> WhyAsync(string query)
    {
        var refused = await RefusedAsync(query);
        return (refused.Message, refused.Position);
    }

    private static (int Sources, int Jobs, int Campaigns, int Matching) Counts(TaggedPage page) => (page.Sources, page.Jobs, page.Campaigns, page.Matching);

    private static List<string> Ids(TaggedPage page) => [.. page.Rows.Select(r => r.Id)];

    /// <summary>The profile the design's campaigns ran, as a file that could not be read.</summary>
    private sealed class UnreadProfile : IProfileStore
    {
        public Task<IReadOnlyList<ProfileFile>> ReadAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProfileFile>>([new ProfileFile(DesignCatalog.Profile, $"profiles/{DesignCatalog.Profile}.json", null, ["$: not read"])]);

        public Task<Profile> LoadAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SetAutoApproveAsync(string id, bool isOn, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProfileFile> ReadAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
