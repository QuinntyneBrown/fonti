// Acceptance Test
// Traces to: L2-005
// Description: any command creates the data folder that FONTI_HOME names and brings the catalog to
// the current schema, and a catalog that cannot be opened is reported.

namespace Fonti.Cli.Tests.Acceptance;

public class CatalogSetUpTests
{
    [Fact]
    public void Any_command_brings_the_catalog_to_the_current_schema()
    {
        using var home = new TemporaryHome();

        CliRunner.Run(home, "topics");

        Assert.Equal(home.Catalog.Database.KnownMigrations, home.Catalog.Database.Applied);
    }

    [Fact]
    public void The_data_folder_holds_a_folder_for_each_kind_of_file()
    {
        using var home = new TemporaryHome();

        CliRunner.Run(home, "topics");

        foreach (var folder in new[] { "profiles", "adapters", "output", "logs" })
        {
            Assert.True(Directory.Exists(Path.Combine(home.Path, folder)), $"{folder}/ is missing");
        }
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("--version")]
    [InlineData("srouces")]
    public void Help_version_and_invalid_input_create_nothing(string argument)
    {
        using var home = new TemporaryHome();

        CliRunner.Run(home, argument);

        Assert.False(Directory.Exists(home.Path));
        Assert.Empty(home.Catalog.Database.Applied);
    }

    [Fact]
    public void A_catalog_that_cannot_be_opened_is_reported_and_exits_with_1()
    {
        using var home = new TemporaryHome();
        home.Catalog.Database.Damage = "file is not a database";

        var result = CliRunner.Run(home, "topics");

        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("fonti: ", result.Error);
        Assert.Contains(home.Catalog.Database.Location, result.Error);
        Assert.Contains("file is not a database", result.Error);
        Assert.DoesNotContain("   at ", result.Error);
    }
}
