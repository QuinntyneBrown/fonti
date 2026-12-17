using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fonti.Application;
using Fonti.Application.Settings;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Files;

namespace Fonti.Infrastructure.Settings;

/// <summary>Keeps the settings in config.json in the data folder (L2-061).</summary>
public sealed class SettingsFile(DataFolder folder) : ISettingsStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.Strict,
    };

    public async Task<FontiSettings> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(folder.Config))
        {
            return new FontiSettings();
        }

        FontiSettings? settings;
        try
        {
            await using var file = File.OpenRead(folder.Config);
            settings = await JsonSerializer.DeserializeAsync<FontiSettings>(file, Json, cancellationToken);
        }
        catch (JsonException failure)
        {
            throw new FontiException($"The settings in {folder.Config} could not be read. Correct the file and try again.", failure);
        }

        settings ??= new FontiSettings();
        if (Setting.All.FirstOrDefault(s => !s.IsValid(settings)) is { } broken)
        {
            throw new FontiException($"The setting '{broken.Key}' in {folder.Config} is not valid. {broken.Rule}");
        }

        return settings;
    }

    public Task SaveAsync(FontiSettings settings, CancellationToken cancellationToken) =>
        AtomicFile.WriteAsync(folder.Config, file => JsonSerializer.SerializeAsync(file, settings, Json, cancellationToken));
}
