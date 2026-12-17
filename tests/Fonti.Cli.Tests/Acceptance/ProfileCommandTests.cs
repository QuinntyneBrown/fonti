// Acceptance Test
// Traces to: L2-038, L2-048
// Description: fonti profile shows one profile, and turns its automatic approval on or off without
// changing anything else in the owner's file.

using System.Text.Json;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class ProfileCommandTests : IDisposable
{
    private const string Profile = "gta-pregnancy-early-years";

    private readonly TemporaryHome home = new();

    private string File => Path.Combine(home.Path, "profiles", $"{Profile}.json");

    public void Dispose() => home.Dispose();

    [Fact]
    public void A_profile_is_shown()
    {
        var text = CliRunner.Run(home, "profile", Profile).Output;

        Assert.Contains("Pregnancy and the early years in the GTA", text);
        Assert.Contains("Greater Toronto Area", text);
        Assert.Contains("Baby shows and fairs", text);
        Assert.Matches(@"Automatic approval\s+On", text);
    }

    [Fact]
    public void Automatic_approval_is_on_when_the_first_profile_is_installed() => Assert.True(AutoApprove());

    [Fact]
    public void Automatic_approval_can_be_turned_off_and_on_again()
    {
        CliRunner.Run(home, "profiles");
        var before = System.IO.File.ReadAllText(File);

        var off = CliRunner.Run(home, "profile", Profile, "--auto-approve", "off");

        Assert.Equal((0, "Automatic approval is off."), (off.ExitCode, off.Output.Trim()));
        Assert.False(AutoApprove());
        Assert.Equal(before.Replace("\"autoApprove\": true", "\"autoApprove\": false"), System.IO.File.ReadAllText(File));

        CliRunner.Run(home, "profile", Profile, "--auto-approve", "on");

        Assert.Equal(before, System.IO.File.ReadAllText(File));
    }

    [Theory]
    [InlineData("No profile with that ID.", "knitting")]
    [InlineData("No profile with that ID.", "knitting", "--auto-approve", "off")]
    [InlineData("off", Profile, "--auto-approve", "maybe")]
    public void A_wrong_choice_is_refused(string message, params string[] args)
    {
        var result = CliRunner.Run(home, ["profile", .. args]);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains(message, result.Error);
    }

    private bool AutoApprove() =>
        JsonDocument.Parse(CliRunner.Run(home, "profile", Profile, "--json").Output).RootElement.GetProperty("autoApprove").GetBoolean();
}
