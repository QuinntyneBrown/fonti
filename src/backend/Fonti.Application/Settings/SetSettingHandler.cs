namespace Fonti.Application.Settings;

/// <summary>Changes one setting and keeps the others (L2-061).</summary>
public sealed class SetSettingHandler(ISettingsStore store)
{
    public async Task HandleAsync(Setting setting, string value, CancellationToken cancellationToken)
    {
        var settings = await store.LoadAsync(cancellationToken);
        await store.SaveAsync(setting.Apply(settings, value), cancellationToken);
    }
}
