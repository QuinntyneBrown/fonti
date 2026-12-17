namespace Fonti.Cli.Tests;

public class SuggestionsTests
{
    [Theory]
    [InlineData("srouces", "sources")]
    [InlineData("sorce", "source")]
    [InlineData("campain", "campaign")]
    [InlineData("profiels", "profiles")]
    public void Suggests_the_closest_name(string typed, string expected)
    {
        Assert.Equal(expected, Suggestions.Closest(typed, ["source", "sources", "campaign", "profile", "profiles"]));
    }

    [Fact]
    public void Suggests_nothing_when_no_name_is_close()
    {
        Assert.Null(Suggestions.Closest("xyzzy", ["sources", "campaign"]));
    }
}
