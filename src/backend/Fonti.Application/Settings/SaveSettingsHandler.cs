namespace Fonti.Application.Settings;

/// <summary>Values the Settings screen refused, by setting key, each with its rule. Nothing was saved.</summary>
public sealed class InvalidSettingsException(IReadOnlyDictionary<string, string> errors)
    : InvalidInputException(string.Join(" ", errors.Values))
{
    public IReadOnlyDictionary<string, string> Errors { get; } = errors;
}

/// <summary>
/// Saves the settings the Settings screen sends, by the rules of <c>fonti config set</c>: all of them
/// or none, and the settings it does not show, such as import targets, are kept (L2-061, L2-024, L2-046).
/// </summary>
public sealed class SaveSettingsHandler(ISettingsStore store)
{
    /// <param name="values">Text by setting key, such as "delay" → "1.5".</param>
    /// <exception cref="InvalidSettingsException">A value does not meet its rule, or a key is unknown.</exception>
    public async Task<FontiSettings> HandleAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        var settings = await store.LoadAsync(cancellationToken);
        var errors = new Dictionary<string, string>();
        foreach (var (key, text) in values)
        {
            if (Setting.Find(key) is not { } setting || key == "model-key-env")
            {
                // The key's variable is named in config.json or with fonti config set, never in the browser.
                errors[key] = "This setting can't be changed here.";
                continue;
            }

            try
            {
                settings = setting.Apply(settings, text);
            }
            catch (InvalidInputException problem)
            {
                errors[key] = problem.Message;
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidSettingsException(errors);
        }

        await store.SaveAsync(settings, cancellationToken);
        return settings;
    }
}
