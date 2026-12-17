using System.Text.Encodings.Web;
using System.Text.Json;

namespace Fonti.Application.Secrets;

/// <summary>
/// Replaces every secret Fonti has used with *** in text that leaves it: log lines, errors, run
/// records and output (L2-031).
/// </summary>
public sealed class SecretMasker
{
    public const string Mark = "***";

    /// <summary>Anything shorter is no secret, and masking it would garble ordinary text.</summary>
    private const int Shortest = 4;

    private static readonly JsonSerializerOptions Relaxed = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Lock gate = new();
    private volatile string[] forms = [];

    /// <summary>Remembers a secret in each form it can take: as it is, in a URL and in JSON.</summary>
    public void Register(string value)
    {
        if (value.Trim().Length < Shortest)
        {
            return;
        }

        var inUrl = Uri.EscapeDataString(value);
        string[] added =
        [
            value,
            inUrl,
            inUrl.Replace("%20", "+", StringComparison.Ordinal),
            JsonSerializer.Serialize(value)[1..^1],
            JsonSerializer.Serialize(value, Relaxed)[1..^1],
        ];
        lock (gate)
        {
            // The longest first, so that a form is never left half masked by a shorter one inside it.
            forms = [.. forms.Union(added).OrderByDescending(f => f.Length)];
        }
    }

    public string Mask(string text)
    {
        foreach (var form in forms)
        {
            text = text.Replace(form, Mark, StringComparison.OrdinalIgnoreCase);
        }

        return text;
    }
}
