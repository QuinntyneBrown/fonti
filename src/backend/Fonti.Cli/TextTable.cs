namespace Fonti.Cli;

/// <summary>Lays rows out in columns for a terminal, two spaces apart.</summary>
internal static class TextTable
{
    /// <param name="headings">The column names.</param>
    /// <param name="rows">Each row's cells, and a note shown under the row if there is one.</param>
    public static string Format(IReadOnlyList<string> headings, IEnumerable<(string[] Cells, string? Note)> rows)
    {
        var all = rows.ToList();
        var widths = headings.Select((heading, i) => all.Select(r => r.Cells[i].Length).Append(heading.Length).Max()).ToArray();
        var lines = new List<string> { Line([.. headings]) };
        foreach (var (cells, note) in all)
        {
            lines.Add(Line(cells));
            if (note is not null)
            {
                lines.Add($"  {note.ReplaceLineEndings(" ")}");
            }
        }

        return string.Join(Environment.NewLine, lines);

        string Line(string[] cells) => string.Join("  ", cells.Select((cell, i) => cell.PadRight(widths[i]))).TrimEnd();
    }
}
