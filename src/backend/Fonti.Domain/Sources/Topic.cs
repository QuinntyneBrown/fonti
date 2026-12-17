using System.Globalization;
using System.Text;

namespace Fonti.Domain.Sources;

/// <summary>What a group of sources is about. A profile's topic has the profile's ID as its slug.</summary>
public sealed class Topic(string slug, string name)
{
    /// <summary>The topic's ID: lowercase letters, digits and hyphens (L2-006).</summary>
    public string Slug { get; } = slug;

    public string Name { get; } = name;

    /// <summary>Makes the topic's ID from its name.</summary>
    /// <exception cref="ArgumentException">The name has no letter or digit that an ID can use.</exception>
    public static Topic Named(string name)
    {
        var slug = new StringBuilder();

        // Decomposed, so that é becomes e and an accent, and the accent is left out.
        foreach (var c in name.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(c))
            {
                slug.Append(c);
            }
            else if (slug is [.., not '-'] && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                slug.Append('-');
            }
        }

        return slug.Length == 0
            ? throw new ArgumentException("Give a topic with at least one letter from A to Z or digit.", nameof(name))
            : new Topic(slug.ToString().TrimEnd('-'), name.Trim());
    }
}
