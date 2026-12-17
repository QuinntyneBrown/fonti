namespace Fonti.Application.Settings;

/// <summary>Reads and writes the owner's settings.</summary>
public interface ISettingsStore
{
    Task<FontiSettings> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(FontiSettings settings, CancellationToken cancellationToken);
}
