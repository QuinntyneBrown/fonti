using System.Text.Json;

namespace Fonti.Domain;

/// <summary>The names that requirements, commands and files use for enum values, such as json-api for JsonApi.</summary>
public static class EnumNames
{
    public static string KebabName<T>(this T value)
        where T : struct, Enum => JsonNamingPolicy.KebabCaseLower.ConvertName(value.ToString());

    public static IReadOnlyList<string> All<T>()
        where T : struct, Enum => [.. Enum.GetValues<T>().Select(KebabName)];

    public static T Parse<T>(string name)
        where T : struct, Enum => Enum.GetValues<T>().First(v => KebabName(v).Equals(name, StringComparison.OrdinalIgnoreCase));
}
