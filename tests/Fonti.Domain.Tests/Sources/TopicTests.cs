// Acceptance Test
// Traces to: L2-006
// Description: a topic's ID is a slug of lowercase letters, digits and hyphens made from its name.

using Fonti.Domain.Sources;

namespace Fonti.Domain.Tests.Sources;

public class TopicTests
{
    [Theory]
    [InlineData("Toronto public library events", "toronto-public-library-events")]
    [InlineData("  Kids' sales & swaps (2027)!  ", "kids-sales-swaps-2027")]
    [InlineData("Événements à Montréal", "evenements-a-montreal")]
    [InlineData("gta-pregnancy-early-years", "gta-pregnancy-early-years")]
    public void The_ID_is_a_slug_of_the_name(string name, string slug)
    {
        var topic = Topic.Named(name);

        Assert.Equal((slug, name.Trim()), (topic.Slug, topic.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" -- ")]
    [InlineData("図書館")]
    public void A_name_that_makes_no_ID_is_refused(string name) => Assert.Throws<ArgumentException>(() => Topic.Named(name));
}
