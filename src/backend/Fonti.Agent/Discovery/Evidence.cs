using System.Net;

namespace Fonti.Agent.Discovery;

/// <summary>Checks that what the model quotes is in the page.</summary>
internal static class Evidence
{
    public static bool Holds(this Page page, string? quote) =>
        Letters(quote) is { Length: > 0 } letters && Letters(page.Text).Contains(letters, StringComparison.Ordinal);

    /// <summary>Only letters and digits, because spaces, punctuation and entities are written in many ways.</summary>
    private static string Letters(string? text) =>
        string.Concat(WebUtility.HtmlDecode(text ?? string.Empty).Where(char.IsLetterOrDigit)).ToLowerInvariant();
}
