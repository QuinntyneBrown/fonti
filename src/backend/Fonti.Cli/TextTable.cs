namespace Fonti.Cli;

/// <summary>Lays rows out in columns for a terminal, two spaces apart.</summary>
internal static class TextTable
{
    /// <param name="headings">The column names.</param>
    /// <param name="rows">Each row's cells, and a note shown under the row if there is one.</param>
    public static string Format(IReadOnlyList<string> headings, IEnumerable<(string[] Cells, string? Note)> rows)
    {
        var all = rows.Select(r => (Cells: r.Cells.Select(OneLine).ToArray(), r.Note)).ToList();
        var widths = headings.Select((heading, i) => all.Select(r => r.Cells[i].Length).Append(heading.Length).Max()).ToArray();
        var lines = new List<string> { Line([.. headings]) };
        foreach (var (cells, note) in all)
        {
            lines.Add(Line(cells));
            if (note is not null)
            {
                lines.Add($"  {OneLine(note)}");
            }
        }

        return string.Join(Environment.NewLine, lines);

        string Line(string[] cells) => string.Join("  ", cells.Select((cell, i) => cell.PadRight(widths[i]))).TrimEnd();
    }

    /// <summary>Text from a web page can hold line breaks, which would look like rows of their own.</summary>
    public static string OneLine(string text) => text.ReplaceLineEndings(" ").Replace('\t', ' ');
}
