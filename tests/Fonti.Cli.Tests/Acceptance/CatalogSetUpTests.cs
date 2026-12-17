// Acceptance Test
// Traces to: L2-005
// Description: any command creates fonti.db with the current schema in the data folder, which
// FONTI_HOME sets. The file itself is what is under test, so these tests use a temporary folder.

using Microsoft.Data.Sqlite;

namespace Fonti.Cli.Tests.Acceptance;

public class CatalogSetUpTests
{
    [Fact]
    public void Any_command_creates_the_catalog_with_the_current_schema_in_the_folder_FONTI_HOME_names()
    {
        using var home = new TemporaryHome();

        CliRunner.Run(home, "topics");

        Assert.True(File.Exists(home.Catalog), "fonti.db was not created in FONTI_HOME");
        Assert.Contains("Sources", Tables(home.Catalog));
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
    }

    [Fact]
    public void A_catalog_that_cannot_be_opened_is_reported_and_exits_with_1()
    {
        using var home = new TemporaryHome();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.Catalog, "This is not a database. It is long enough to be read as a header, though.");

        var result = CliRunner.Run(home, "topics");

        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("fonti: ", result.Error);
        Assert.Contains(home.Catalog, result.Error);
        Assert.DoesNotContain("   at ", result.Error);
    }

    private static List<string> Tables(string path)
    {
        using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }
}
