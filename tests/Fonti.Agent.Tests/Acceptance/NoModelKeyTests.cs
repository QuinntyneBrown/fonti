// Acceptance Test
// Traces to: L2-096
// Description: Fonti asks the model only through the Claude Code agent's queue. No code reads a model
// key, and nothing depends on Anthropic's SDK: the one mention of ANTHROPIC_API_KEY takes it out of
// what Claude Code is given, so that it uses the owner's own sign-in.

using Fonti.Agent.ClaudeCode;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Agent.Tests.Acceptance;

public sealed class NoModelKeyTests
{
    private static readonly string Backend = FindBackend();

    [Fact]
    public void The_language_model_is_the_queued_agent()
    {
        var services = new ServiceCollection().AddFontiAgent();

        Assert.Equal(typeof(QueuedAgentModel), services.Single(s => s.ServiceType == typeof(ILanguageModel)).ImplementationType);
    }

    [Fact]
    public void No_code_reads_a_model_key_and_nothing_uses_anthropics_sdk()
    {
        var code = Directory.EnumerateFiles(Backend, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();
        var projects = Directory.EnumerateFiles(Backend, "*.csproj", SearchOption.AllDirectories);

        Assert.NotEmpty(code);
        Assert.Equal(["ProcessClaudeRunner.cs"], code.Where(file => File.ReadAllText(file).Contains("ANTHROPIC_API_KEY", StringComparison.Ordinal)).Select(Path.GetFileName));
        Assert.DoesNotContain(code, file => File.ReadAllText(file).Contains("using Anthropic", StringComparison.Ordinal));
        Assert.DoesNotContain(projects, file => File.ReadAllText(file).Contains("Include=\"Anthropic\"", StringComparison.Ordinal));
    }

    private static string FindBackend()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var backend = Path.Combine(folder.FullName, "src", "backend");
            if (File.Exists(Path.Combine(backend, "Fonti.sln")))
            {
                return backend;
            }
        }

        throw new DirectoryNotFoundException("The repository's src/backend was not found.");
    }
}
