using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Fonti.Domain.Events;

/// <summary>A time a source states, in the profile's time zone if the source gives no offset.</summary>
/// <param name="HasTime">False for a date alone.</param>
public sealed record EventTime(DateTimeOffset At, bool HasTime);

/// <summary>Reads what a source states into Oggio's values, and never guesses one (L2-049).</summary>
public static partial class EventValues
{
    public const int OldestAge = 99;

    /// <summary><c>fonti:&lt;source-id&gt;:</c> and the first 16 hexadecimal characters of the SHA-256 of the key.</summary>
    public static string ExternalId(string sourceId, string key) =>
        $"fonti:{sourceId}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16]}";

    /// <summary>
    /// An ISO 8601 time as the adapter gives it. Without an offset, it takes the zone's offset on that
    /// date, so that daylight saving time is right (L2-042).
    /// </summary>
    public static EventTime? Time(string? value, TimeZoneInfo zone)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            var midnight = day.ToDateTime(TimeOnly.MinValue);
            return new EventTime(new DateTimeOffset(midnight, zone.GetUtcOffset(midnight)), false);
        }

        if (HasOffset().IsMatch(value) && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var stated))
        {
            return new EventTime(stated, true);
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            return new EventTime(new DateTimeOffset(local, zone.GetUtcOffset(local)), true);
        }

        return null;
    }

    /// <summary>0 for free, or one stated price. A range, a sliding scale or a price that depends on membership is null.</summary>
    public static decimal? Price(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        if (Free().IsMatch(text))
        {
            return 0;
        }

        return OnePrice().Match(text) is { Success: true } match
            && decimal.TryParse(match.Groups["amount"].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)
                ? price
                : null;
    }

    /// <summary>Stated ages as whole years, from youngest to oldest, or null if no age is stated as a number.</summary>
    public static (int Min, int Max)? Ages(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        if (Range().Match(text) is { Success: true } range)
        {
            var toUnit = range.Groups["to"].Value;
            var fromUnit = range.Groups["from"].Success ? range.Groups["from"].Value : toUnit;
            return (Years(range.Groups["min"].Value, fromUnit, up: false), Years(range.Groups["max"].Value, toUnit, up: true));
        }

        if (AndUp().Match(text) is { Success: true } up)
        {
            return (Years(up.Groups["min"].Value, up.Groups["unit"].Value, up: false), OldestAge);
        }

        if (Under().Match(text) is { Success: true } under)
        {
            var below = int.Parse(under.Groups["max"].Value, CultureInfo.InvariantCulture);
            return Months(under.Groups["unit"].Value) ? (0, (below - 1) / 12) : (0, Math.Max(below - 1, 0));
        }

        if (One().Match(text) is { Success: true } one)
        {
            var years = Years(one.Groups["age"].Value, one.Groups["unit"].Value, up: false);
            return (years, years);
        }

        return null;
    }

    /// <summary>Months become years: rounded down for the youngest age and up for the oldest.</summary>
    private static int Years(string number, string unit, bool up)
    {
        var value = int.Parse(number, CultureInfo.InvariantCulture);
        return !Months(unit) ? value : up ? (value + 11) / 12 : value / 12;
    }

    private static bool Months(string unit) => unit.StartsWith('m');

    [GeneratedRegex(@"[+-]\d{2}:?\d{2}$|Z$")]
    private static partial Regex HasOffset();

    [GeneratedRegex(@"^(free\b|no (cost|charge)\b|\$?0(\.00)?$)", RegexOptions.IgnoreCase)]
    private static partial Regex Free();

    [GeneratedRegex(@"^(?:[A-Z]{0,3}\$\s?)?(?<amount>\d+(?:\.\d{1,2})?)(?:\s?(?:CAD|per (?:person|child)))?$", RegexOptions.IgnoreCase)]
    private static partial Regex OnePrice();

    [GeneratedRegex(@"(?<min>\d{1,2})\s*(?<from>months?|mos?|years?|yrs?)?\s*(?:-|–|to)\s*(?<max>\d{1,2})\s*(?<to>months?|mos?|years?|yrs?)?", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex Range();

    [GeneratedRegex(@"(?<min>\d{1,2})\s*(?<unit>months?|years?|yrs?)?\s*(?:\+|and (?:up|older|over))", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex AndUp();

    [GeneratedRegex(@"under\s*(?<max>\d{1,2})\s*(?<unit>months?|years?|yrs?)?", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex Under();

    [GeneratedRegex(@"^(?:ages?\s*)?(?<age>\d{1,2})\s*(?<unit>months?|years?|yrs?)(?: old)?$", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture)]
    private static partial Regex One();
}
