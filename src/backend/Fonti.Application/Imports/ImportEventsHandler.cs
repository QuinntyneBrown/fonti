using System.Runtime.ExceptionServices;
using System.Text.RegularExpressions;
using Fonti.Application.Runs;
using Fonti.Application.Secrets;
using Fonti.Application.Settings;
using Fonti.Domain.Runs;
using Fonti.Domain.Secrets;

namespace Fonti.Application.Imports;

public sealed record ImportEvents(string Path, string Target);

public sealed record ImportedFile(string Path, int Inserted, int Updated, int Unchanged);

public sealed record ImportReport(ImportTarget Target, IReadOnlyList<ImportedFile> Files)
{
    public int Inserted => Files.Sum(f => f.Inserted);

    public int Updated => Files.Sum(f => f.Updated);

    public int Unchanged => Files.Sum(f => f.Unchanged);
}

/// <summary>
/// fonti import: checks every file against Oggio's format first, then writes each file's events in
/// one transaction, matched by externalId (L2-021, L2-022). Both passes read a file one event at a
/// time, so its size does not set the memory an import needs (L2-032). Each import is recorded as a
/// run, which fails with the import's problem when nothing is written (L2-036).
/// </summary>
public sealed partial class ImportEventsHandler(
    ISettingsStore settings, IEventFileReader reader, IImportTargets targets, ISecretResolver secrets, RunRecorder recorder)
{
    public const int ProblemsShown = 10;

    public async Task<ImportReport> HandleAsync(ImportEvents command, CancellationToken cancellationToken)
    {
        var target = (await settings.LoadAsync(cancellationToken)).Targets.FirstOrDefault(t => t.Name == command.Target)
            ?? throw new InvalidInputException(
                $"No import target is named {command.Target}. Add one with: fonti target add {command.Target} --kind sqlite --path <file>");
        var paths = FilesAt(command.Path);
        ImportReport? report = null;
        Exception? failed = null;
        await recorder.RecordAsync(Subject(paths), async (_, stopping) =>
        {
            try
            {
                report = await ImportAsync(target, paths, stopping);
                return new RunOutcome(report.Inserted + report.Updated, Path.GetFullPath(command.Path));
            }
            catch (Exception failure) when (failure is not OperationCanceledException)
            {
                failed = failure;
                throw;
            }
        }, cancellationToken);

        if (failed is not null)
        {
            ExceptionDispatchInfo.Throw(failed);
        }

        return report!;
    }

    private async Task<ImportReport> ImportAsync(ImportTarget target, List<string> paths, CancellationToken cancellationToken)
    {
        List<(string Path, IReadOnlyList<string> Problems)> files = [];
        foreach (var path in paths)
        {
            files.Add((path, await reader.CheckAsync(path, cancellationToken)));
        }

        if (files.Any(f => f.Problems.Count > 0))
        {
            throw new InvalidInputException(Problems(files));
        }

        var connection = target.ConnectionEnv is { } name ? secrets.Resolve(new SecretRef(name)) : null;
        List<ImportedFile> imported = [];
        foreach (var (file, _) in files)
        {
            imported.Add(await ImportAsync(target, connection, file, imported.Count, cancellationToken));
        }

        return new ImportReport(target, imported);
    }

    /// <summary>
    /// The source and topic of what is imported, when the files say: Fonti writes a source's files to
    /// output/&lt;topic&gt;/&lt;source-id&gt;/, and to output/no-topic/&lt;source-id&gt;/ for a source in no topic.
    /// </summary>
    private static RunSubject Subject(List<string> paths)
    {
        var folders = paths.Select(Path.GetDirectoryName).Distinct().ToList();
        var sources = folders.Select(folder => Path.GetFileName(folder) is { } name && SourceFolder().IsMatch(name) ? name : null).Distinct().ToList();
        var topics = folders.Select(folder => Path.GetFileName(Path.GetDirectoryName(folder))).Distinct().ToList();
        var bySource = sources is [{ } source] ? source : null;
        var topic = sources.All(s => s is not null) && topics is [{ } one] && one != "no-topic" ? one : null;
        return new RunSubject(RunKind.Import, bySource, topic);
    }

    [GeneratedRegex(@"^src_\d{4,}$")]
    private static partial Regex SourceFolder();

    /// <summary>A file, or every .json file in a folder and its folders, oldest first by its name's time (L2-022).</summary>
    private static List<string> FilesAt(string path)
    {
        if (File.Exists(path))
        {
            return [Path.GetFullPath(path)];
        }

        if (!Directory.Exists(path))
        {
            throw new InvalidInputException($"There is no file or folder at {path}.");
        }

        var found = Directory.EnumerateFiles(Path.GetFullPath(path), "*.json", SearchOption.AllDirectories)
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ThenBy(f => f, StringComparer.Ordinal)
            .ToList();
        return found.Count > 0 ? found : throw new InvalidInputException($"There are no .json files in {path}.");
    }

    private static string Problems(List<(string Path, IReadOnlyList<string> Problems)> files)
    {
        List<string> lines = ["Nothing was imported, because these files do not fit Oggio's format:"];
        var shown = 0;
        foreach (var file in files.Where(f => f.Problems.Count > 0))
        {
            if (shown < ProblemsShown)
            {
                lines.Add(file.Path);
                lines.AddRange(file.Problems.Take(ProblemsShown - shown).Select(problem => "  " + problem));
            }

            shown += file.Problems.Count;
        }

        if (shown > ProblemsShown)
        {
            lines.Add($"  and {shown - ProblemsShown} more.");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private async Task<ImportedFile> ImportAsync(ImportTarget target, string? connection, string file, int before, CancellationToken cancellationToken)
    {
        int inserted = 0, updated = 0, unchanged = 0;
        try
        {
            await using var table = await targets.OpenAsync(target, connection, cancellationToken);
            await foreach (var found in reader.ReadAsync(file, cancellationToken))
            {
                switch (await table.FindAsync(found.ExternalId, cancellationToken))
                {
                    case null:
                        await table.InsertAsync(found, cancellationToken);
                        inserted++;
                        break;
                    case var existing when existing == found:
                        unchanged++;
                        break;
                    default:
                        await table.UpdateAsync(found, cancellationToken);
                        updated++;
                        break;
                }
            }

            await table.CommitAsync(cancellationToken);
        }
        catch (Exception failure) when (failure is not (OperationCanceledException or FontiException))
        {
            var earlier = before == 0 ? string.Empty : $" The {(before == 1 ? "file" : $"{before} files")} before it stay imported.";
            throw new FontiException($"Importing {file} failed: {failure.Message} Nothing from this file was imported.{earlier}", failure);
        }

        return new ImportedFile(file, inserted, updated, unchanged);
    }
}
