using System.Globalization;
using System.Text;

namespace Fonti.Domain.Robots;

/// <summary>The rules one robots.txt sets for one crawler, read as RFC 9309 describes (L2-023).</summary>
public sealed class RobotsRules
{
    private readonly List<(string[] Parts, bool ToEnd, int Length, bool Allow)> rules = [];

    private RobotsRules()
    {
    }

    /// <summary>The least time the site asks for between two requests.</summary>
    public TimeSpan? CrawlDelay { get; private set; }

    /// <summary>Reads the groups that name the product, or the groups for everyone if none does.</summary>
    public static RobotsRules Parse(string file, string product)
    {
        var named = new RobotsRules();
        var everyone = new RobotsRules();
        var isNamed = false;
        var current = new HashSet<RobotsRules>();
        var readingAgents = false;

        foreach (var line in file.TrimStart('\uFEFF').Split('\n', '\r'))
        {
            var text = line.Split('#', 2)[0];
            var colon = text.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            var field = text[..colon].Trim().ToLowerInvariant();
            var value = text[(colon + 1)..].Trim();
            if (field == "user-agent")
            {
                if (!readingAgents)
                {
                    current.Clear();
                }

                readingAgents = true;
                if (value == "*")
                {
                    current.Add(everyone);
                }
                else if (value.Split('/', ' ')[0].Equals(product, StringComparison.OrdinalIgnoreCase))
                {
                    current.Add(named);
                    isNamed = true;
                }
            }
            else if (field is "allow" or "disallow" or "crawl-delay")
            {
                readingAgents = false;
                foreach (var group in current)
                {
                    group.Add(field, value);
                }
            }
        }

        return isNamed ? named : everyone;
    }

    /// <summary>The longest rule that matches decides, and Allow wins a tie.</summary>
    public bool Allows(string pathAndQuery)
    {
        if (pathAndQuery == "/robots.txt")
        {
            return true;
        }

        var path = Normalize(pathAndQuery);
        var longest = -1;
        var allowed = true;
        foreach (var rule in rules)
        {
            if (rule.Length >= longest && (rule.Length > longest || rule.Allow) && Matches(path, rule.Parts, rule.ToEnd))
            {
                longest = rule.Length;
                allowed = rule.Allow;
            }
        }

        return allowed;
    }

    private void Add(string field, string value)
    {
        if (field == "crawl-delay")
        {
            if (double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds) && seconds <= 86_400)
            {
                CrawlDelay = TimeSpan.FromSeconds(Math.Max(seconds, CrawlDelay?.TotalSeconds ?? 0));
            }
        }
        else if (value.Length > 0)
        {
            var pattern = Normalize(value);
            var toEnd = pattern.EndsWith('$');
            rules.Add(((toEnd ? pattern[..^1] : pattern).Split('*'), toEnd, pattern.Length, field == "allow"));
        }
    }

    /// <summary>Finds each part in turn. Taking the first place each fits is enough, so the time stays linear.</summary>
    private static bool Matches(string path, string[] parts, bool toEnd)
    {
        if (!path.StartsWith(parts[0], StringComparison.Ordinal))
        {
            return false;
        }

        var at = parts[0].Length;
        if (parts.Length == 1)
        {
            return !toEnd || at == path.Length;
        }

        foreach (var part in parts[1..^1])
        {
            var found = path.IndexOf(part, at, StringComparison.Ordinal);
            if (found < 0)
            {
                return false;
            }

            at = found + part.Length;
        }

        return toEnd
            ? path.Length - parts[^1].Length >= at && path.EndsWith(parts[^1], StringComparison.Ordinal)
            : path.IndexOf(parts[^1], at, StringComparison.Ordinal) >= 0;
    }

    /// <summary>Writes the same path the same way, however it was escaped.</summary>
    private static string Normalize(string path)
    {
        var bytes = Encoding.UTF8.GetBytes(path);
        var normal = new StringBuilder(bytes.Length);
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            if (value == '%' && i + 2 < bytes.Length && char.IsAsciiHexDigit((char)bytes[i + 1]) && char.IsAsciiHexDigit((char)bytes[i + 2]))
            {
                value = Convert.ToByte($"{(char)bytes[i + 1]}{(char)bytes[i + 2]}", 16);
                i += 2;
                if (!char.IsAsciiLetterOrDigit((char)value) && value is not ((byte)'-' or (byte)'.' or (byte)'_' or (byte)'~'))
                {
                    normal.Append('%').Append(value.ToString("X2", CultureInfo.InvariantCulture));
                    continue;
                }
            }

            if (value < 0x80)
            {
                normal.Append((char)value);
            }
            else
            {
                normal.Append('%').Append(value.ToString("X2", CultureInfo.InvariantCulture));
            }
        }

        return normal.ToString();
    }
}
