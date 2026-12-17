using System.Text.Encodings.Web;
using System.Text.Json;
using Fonti.Application.Settings;
using Fonti.Infrastructure;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.DataFolders;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Cli;

/// <summary>One run of the fonti command: its services, which are made on first use, and its output.</summary>
internal sealed class CliContext(TextWriter output, Func<string, string?> environment) : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonFormat = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly Lazy<ServiceProvider> services = new(() => new ServiceCollection()
        .AddFontiInfrastructure(environment)
        .AddScoped<SetSettingHandler>()
        .BuildServiceProvider(validateScopes: true));

    /// <summary>Creates the data folder and brings the catalog up to date, before the command runs (L2-005).</summary>
    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        services.Value.GetRequiredService<DataFolder>().Create();
        await using var scope = services.Value.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CatalogMigrator>().MigrateAsync(cancellationToken);
    }

    public AsyncServiceScope Scope() => services.Value.CreateAsyncScope();

    /// <summary>Prints the result as text or, with --json, as one JSON document (L2-037).</summary>
    public void Write(bool json, object value, string text) =>
        output.WriteLine(json ? JsonSerializer.Serialize(value, JsonFormat) : text);

    public async ValueTask DisposeAsync()
    {
        if (services.IsValueCreated)
        {
            await services.Value.DisposeAsync();
        }
    }
}
