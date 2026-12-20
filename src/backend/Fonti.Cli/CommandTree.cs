using System.CommandLine;
using Fonti.Cli.Commands;

namespace Fonti.Cli;

/// <summary>
/// The fonti commands and their options.
/// </summary>
internal static class CommandTree
{
    public static readonly Option<bool> Json = new("--json")
    {
        Description = "Print the result as one JSON document on standard output",
        Recursive = true,
    };

    public static readonly Option<bool> Verbose = new("--verbose")
    {
        Description = "Also print each HTTP request on standard error",
        Recursive = true,
    };

    public static RootCommand Build(CliContext context)
    {
        var root = new RootCommand("Fonti finds data sources for a topic, collects their events and imports them.");
        root.Options.Add(Json);
        root.Options.Add(Verbose);

        root.Subcommands.Add(DiscoverCommand.Build(context));
        root.Subcommands.Add(SourcesCommand.Build(context));
        root.Subcommands.Add(SourceCommand.Build(context, SourceId()));
        root.Subcommands.Add(ReviewCommands.Approve(context, SourceId()));
        root.Subcommands.Add(ReviewCommands.Reject(context, SourceId()));
        root.Subcommands.Add(ReviewCommands.Retire(context, SourceId()));
        root.Subcommands.Add(Group("adapter", "Generate, record and test a source's adapter",
            AdapterCommands.Generate(context, SourceId()),
            AdapterCommands.Record(context, SourceId()),
            AdapterCommands.Test(context, SourceId())));
        root.Subcommands.Add(RunCommand.Build(context));
        root.Subcommands.Add(ScheduleCommand.Build(context, SourceId()));
        root.Subcommands.Add(ImportCommand.Build(context));
        root.Subcommands.Add(TargetCommand.Build(context));
        root.Subcommands.Add(TopicsCommand.Build(context));
        root.Subcommands.Add(ProfilesCommand.Build(context));
        root.Subcommands.Add(ProfileCommand.Build(context));
        root.Subcommands.Add(CampaignCommand.Build(context));
        root.Subcommands.Add(RunsCommand.Build(context));
        root.Subcommands.Add(Group("config", "Change Fonti's settings",
            ConfigSetCommand.Show(context), ConfigSetCommand.Build(context)));
        root.Subcommands.Add(ServeCommand.Build(context));
        root.Subcommands.Add(AgentCommand.Build(context));

        return root;
    }

    private static Command Group(string name, string description, params Command[] subcommands)
    {
        var command = new Command(name, description);
        foreach (var subcommand in subcommands)
        {
            command.Subcommands.Add(subcommand);
        }

        return command;
    }

    private static Argument<string> SourceId() => Arg("source-id", "The source's catalog ID, such as src_0001");

    private static Argument<string> Arg(string name, string description, bool optional = false) => new(name)
    {
        Description = description,
        Arity = optional ? ArgumentArity.ZeroOrOne : ArgumentArity.ExactlyOne,
    };
}
