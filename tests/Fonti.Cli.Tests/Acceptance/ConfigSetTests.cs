// Acceptance Test
// Traces to: L2-061, L2-024, L2-031
// Description: fonti config set saves a setting in config.json, refuses a value out of range
// with exit code 2, and never accepts a key where the name of an environment variable belongs.

using System.Text.Json;

namespace Fonti.Cli.Tests.Acceptance;

public class ConfigSetTests
{
    // L2-098
    [Fact]
    public void Show_and_set_the_runtime_agent_destination()
    {
        using var home = new TemporaryHome();
        Assert.Contains("here", CliRunner.Run(home, "config", "show").Output);
        Assert.Equal(0, CliRunner.Run(home, "config", "set", "agent-queue", "tutti").ExitCode);
        Assert.Equal(2, CliRunner.Run(home, "config", "set", "tutti-address", "https://user:secret@host").ExitCode);
        Assert.Equal(2, CliRunner.Run(home, "config", "set", "agent-queue", "other").ExitCode);
        var shown = CliRunner.Run(home, "config", "show");
        Assert.Contains("agent-queue: tutti", shown.Output);
        Assert.Contains("https://tutti.local", shown.Output);
        Assert.DoesNotContain("secret", shown.Output);
    }

    [Theory]
    [InlineData("contact", "you@example.com", "contact")]
    [InlineData("contact", "https://example.com/about", "contact")]
    [InlineData("model", "claude-haiku-5-5", "model")]
    public void A_text_setting_is_saved(string key, string value, string property)
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "config", "set", key, value);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(value, result.Output);
        Assert.Equal(value, Saved(home).GetProperty(property).GetString());
    }

    [Theory]
    [InlineData("delay", "1.5", "delaySeconds", 1.5)]
    [InlineData("max-requests-per-day", "100000", "maxRequestsPerDay", 100000)]
    [InlineData("max-tokens-per-day", "500000", "maxTokensPerDay", 500000)]
    public void A_number_is_saved(string key, string value, string property, double expected)
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "config", "set", key, value);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(expected, Saved(home).GetProperty(property).GetDouble());
    }

    [Fact]
    public void Setting_one_value_keeps_the_others()
    {
        using var home = new TemporaryHome();

        CliRunner.Run(home, "config", "set", "contact", "you@example.com");
        CliRunner.Run(home, "config", "set", "delay", "2");

        Assert.Equal("you@example.com", Saved(home).GetProperty("contact").GetString());
    }

    [Theory]
    [InlineData("contact", "quinn", "Enter an email address or a web address")]
    [InlineData("contact", "ftp://example.com", "Enter an email address or a web address")]
    [InlineData("contact", "you@example.com)\r\nX-Evil: 1", "Enter an email address or a web address")]
    [InlineData("delay", "0.5", "Enter at least 1 second.")]
    [InlineData("delay", "NaN", "Enter at least 1 second.")]
    [InlineData("max-requests-per-day", "100001", "Enter a whole number from 1 to 100,000.")]
    [InlineData("max-tokens-per-day", "0", "Enter a whole number of at least 1.")]
    [InlineData("model", " ", "Enter the name of a model.")]
    public void A_value_out_of_range_is_refused_with_exit_code_2_and_saves_nothing(string key, string value, string message)
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "config", "set", key, value);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
        Assert.False(File.Exists(home.Config));
    }

    [Fact]
    public void The_model_needs_no_key_so_there_is_no_setting_for_one_and_a_key_given_is_not_repeated()
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "config", "set", "model-key-env", "sk-ant-not-a-real-key");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("model-key-env", result.Error);
        Assert.DoesNotContain("sk-ant", result.Error + result.Output);
        Assert.False(File.Exists(home.Config));
    }

    [Fact]
    public void An_unknown_setting_suggests_the_closest_one_and_exits_with_2()
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "config", "set", "contcat", "you@example.com");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Did you mean 'contact'?", result.Error);
    }

    [Fact]
    public void Json_prints_one_document()
    {
        using var home = new TemporaryHome();

        var result = CliRunner.Run(home, "config", "set", "contact", "you@example.com", "--json");

        var document = JsonDocument.Parse(result.Output).RootElement;
        Assert.Equal("contact", document.GetProperty("key").GetString());
        Assert.Equal("you@example.com", document.GetProperty("value").GetString());
    }

    [Fact]
    public void A_damaged_config_file_is_reported_and_left_as_it_is()
    {
        using var home = new TemporaryHome();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.Config, "{ \"contact\": ");

        var result = CliRunner.Run(home, "config", "set", "delay", "2");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(home.Config, result.Error);
        Assert.Equal("{ \"contact\": ", File.ReadAllText(home.Config));
    }

    [Fact]
    public void A_value_edited_by_hand_must_meet_the_same_rule()
    {
        using var home = new TemporaryHome();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.Config, "{ \"delaySeconds\": 0.1 }");

        var result = CliRunner.Run(home, "config", "set", "contact", "you@example.com");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(home.Config, result.Error);
        Assert.Contains("Enter at least 1 second.", result.Error);
        Assert.Equal("{ \"delaySeconds\": 0.1 }", File.ReadAllText(home.Config));
    }

    private static JsonElement Saved(TemporaryHome home) =>
        JsonDocument.Parse(File.ReadAllText(home.Config)).RootElement;
}
