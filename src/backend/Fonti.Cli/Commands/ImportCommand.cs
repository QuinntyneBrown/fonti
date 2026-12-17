using System.CommandLine;
using Fonti.Application.Imports;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli.Commands;

/// <summary>fonti import: writes a file's or a folder's events to an import target (L2-021, L2-022).</summary>
internal static class ImportCommand
{
    public static Command Build(CliContext context)
    {
        var path = new Argument<string>("path") { Description = "The output file or folder" };
        var target = new Option<string>("--target") { Description = "The import target's name", Required = true };
        var command = new Command("import", "Import an output file or folder into a database") { path, target };
        command.SetAction(async (result, cancellationToken) =>
        {
            await using var scope = context.Scope();
            var report = await scope.ServiceProvider.GetRequiredService<ImportEventsHandler>()
                .HandleAsync(new ImportEvents(result.GetRequiredValue(path), result.GetRequiredValue(target)), cancellationToken);
            context.Write(result.GetValue(CommandTree.Json), new
            {
                target = report.Target.Name,
                inserted = report.Inserted,
                updated = report.Updated,
                unchanged = report.Unchanged,
                files = report.Files.Select(f => new { path = f.Path, inserted = f.Inserted, updated = f.Updated, unchanged = f.Unchanged }),
            }, Text(report));
            return ExitCodes.Success;
        });
        return command;
    }

    private static string Text(ImportReport report)
    {
        var total = $"{report.Inserted} inserted, {report.Updated} updated, {report.Unchanged} unchanged.";
        if (report.Files.Count == 1)
        {
            return $"Imported {report.Files[0].Path} into {report.Target.Name}: {total}";
        }

        var lines = report.Files.Select(f => $"{f.Path}: {f.Inserted} inserted, {f.Updated} updated, {f.Unchanged} unchanged.")
            .Append($"Imported {report.Files.Count} files: {total}");
        return string.Join(Environment.NewLine, lines);
    }
}
