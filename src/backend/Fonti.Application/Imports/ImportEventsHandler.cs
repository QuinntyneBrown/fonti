using Fonti.Application.Secrets;
using Fonti.Application.Settings;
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
/// time, so its size does not set the memory an import needs (L2-032).
/// </summary>
public sealed class ImportEventsHandler(ISettingsStore settings, IEventFileReader reader, IImportTargets targets, ISecretResolver secrets)
{
    public const int ProblemsShown = 10;

    public async Task<ImportReport> HandleAsync(ImportEvents command, CancellationToken cancellationToken)
    {
        var target = (await settings.LoadAsync(cancellationToken)).Targets.FirstOrDefault(t => t.Name == command.Target)
            ?? throw new InvalidInputException(
                $"No import target is named {command.Target}. Add one with: fonti target add {command.Target} --kind sqlite --path <file>");
        List<(string Path, IReadOnlyList<string> Problems)> files = [];
        foreach (var path in FilesAt(command.Path))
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
