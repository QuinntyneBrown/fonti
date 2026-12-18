using System.Text.Json;
using Fonti.Domain.Sources;
using Fonti.Infrastructure.Catalog;

namespace Fonti.Testing;

/// <summary>Tags as a catalog kept them before shared tags: a list of names on the source itself (L2-077).</summary>
public static class LegacyTags
{
    /// <summary>Adds the source with those tag names, as the version before shared tags saved it.</summary>
    public static Source AddTagged(this CatalogContext catalog, Source source, params string[] tags)
    {
        catalog.Add(source);
        catalog.Entry(source).Property("LegacyTags").CurrentValue = JsonSerializer.Serialize(tags);
        return source;
    }
}
