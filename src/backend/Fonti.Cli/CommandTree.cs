using System.CommandLine;
using Fonti.Cli.Commands;

namespace Fonti.Cli;

/// <summary>
/// The fonti commands and their options. Each command's behaviour arrives in the slice that
/// implements it; until then it reports that it is not available yet and exits with code 1.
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

        root.Subcommands.Add(Leaf("discover", "Find sources for a topic or a profile and propose them",
            Arg("topic", "The topic to search for", optional: true),
            Opt<string>("--profile", "The profile whose seed queries guide the search"),
            Opt<int>("--limit", "The most sources to propose")));
        root.Subcommands.Add(Leaf("sources", "List the sources in the catalog",
            Opt<string>("--topic", "Only sources in this topic"),
            Opt<string>("--state", "Only sources in this state")));
        root.Subcommands.Add(Leaf("source", "Show one source", SourceId()));
        root.Subcommands.Add(Leaf("approve", "Approve a proposed source so that it can run", SourceId()));
        root.Subcommands.Add(Leaf("reject", "Reject a proposed source, with a reason", SourceId(),
            Opt<string>("--reason", "Why the source is rejected")));
        root.Subcommands.Add(Leaf("retire", "Retire a source so that it no longer runs", SourceId()));
        root.Subcommands.Add(Group("adapter", "Generate, record and test a source's adapter",
            Leaf("generate", "Generate an adapter for a source", SourceId()),
            Leaf("record", "Record a fixture from a source", SourceId()),
            Leaf("test", "Test a source's adapter against its fixture", SourceId())));
        root.Subcommands.Add(Leaf("run", "Run a source, a topic or every source that is due",
            Arg("source-id", "The source to run", optional: true),
            Opt<string>("--topic", "Run every approved source in this topic"),
            Opt<bool>("--due", "Run every source whose schedule is due"),
            Opt<bool>("--dry-run", "Fetch and map, but write no file")));
        root.Subcommands.Add(Leaf("schedule", "Run a source on an interval", SourceId(),
            Opt<string>("--every", "The interval, such as 6h; at least 15m")));
        root.Subcommands.Add(Leaf("import", "Import an output file or folder into a database",
            Arg("path", "The output file or folder"),
            Opt<string>("--target", "The import target's name")));
        root.Subcommands.Add(Group("target", "Manage the databases that events are imported into",
            Leaf("add", "Add an import target",
                Arg("name", "The target's name"),
                Opt<string>("--kind", "sqlite, postgres or sqlserver"),
                Opt<string>("--path", "The SQLite file"),
                Opt<string>("--connection-env", "The environment variable holding the connection string"))));
        root.Subcommands.Add(Leaf("topics", "List the topics with their sources in each state"));
        root.Subcommands.Add(Leaf("profiles", "List the topic profiles"));
        root.Subcommands.Add(Leaf("profile", "Show one topic profile", Arg("profile-id", "The profile's ID")));
        root.Subcommands.Add(Group("campaign", "Run discovery and collection for a profile unattended",
            Leaf("start", "Start a campaign for a profile",
                Arg("profile-id", "The profile's ID"),
                Opt<string>("--for", "How long the campaign runs, such as 72h")),
            Leaf("stop", "Stop a campaign", Arg("campaign-id", "The campaign's ID")),
            Leaf("resume", "Resume a stopped campaign", Arg("campaign-id", "The campaign's ID")),
            Leaf("status", "Show the progress of campaigns", Arg("campaign-id", "The campaign's ID", optional: true))));
        root.Subcommands.Add(RunsCommand.Build(context));
        root.Subcommands.Add(Group("config", "Change Fonti's settings",
            ConfigSetCommand.Build(context)));
        root.Subcommands.Add(Leaf("serve", "Start the local web interface and the worker",
            Opt<int>("--port", "The port on 127.0.0.1 to listen on"),
            Opt<bool>("--no-open", "Do not open the browser")));

        return root;
    }

    private static Command Leaf(string name, string description, params Symbol[] symbols)
    {
        var command = new Command(name, description);
        foreach (var symbol in symbols)
        {
            switch (symbol)
            {
                case Argument argument: command.Arguments.Add(argument); break;
                case Option option: command.Options.Add(option); break;
            }
        }

        command.SetAction(result =>
        {
            var path = string.Join(' ', Path(result.CommandResult.Command));
            result.InvocationConfiguration.Error.WriteLine($"fonti {path} is not available yet.");
            return ExitCodes.Failure;
        });
        return command;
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

    private static Option<T> Opt<T>(string name, string description) => new(name) { Description = description };

    private static IEnumerable<string> Path(Command command)
    {
        var names = new Stack<string>();
        for (Symbol? s = command; s is Command { } c && c is not RootCommand; s = c.Parents.FirstOrDefault())
        {
            names.Push(c.Name);
        }

        return names;
    }
}
