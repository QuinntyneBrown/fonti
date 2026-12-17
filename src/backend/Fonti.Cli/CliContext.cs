using System.Text.Encodings.Web;
using System.Text.Json;
using Fonti.Adapters;
using Fonti.Agent;
using Fonti.Application.Adapters;
using Fonti.Application.Events;
using Fonti.Application.Runs;
using Fonti.Application.Discovery;
using Fonti.Application.Profiles;
using Fonti.Application.Secrets;
using Fonti.Application.Settings;
using Fonti.Application.Sources;
using Fonti.Infrastructure;
using Fonti.Infrastructure.Catalog;
using Fonti.Infrastructure.DataFolders;
using Fonti.Infrastructure.Profiles;
using Fonti.Infrastructure.Secrets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fonti.Cli;

/// <summary>One run of the fonti command: its services, which are made on first use, and its output.</summary>
internal sealed class CliContext(
    TextWriter output, TextWriter error, Func<string, string?> environment, Action<IServiceCollection>? replace) : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonFormat = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private ServiceProvider? services;

    private ServiceProvider Services => services ?? throw new InvalidOperationException("The command has not been prepared.");

    /// <summary>Creates the data folder and brings the catalog up to date, before the command runs (L2-005).</summary>
    public async Task PrepareAsync(bool verbose, CancellationToken cancellationToken)
    {
        var registered = new ServiceCollection()
            .AddFontiInfrastructure(environment, verbose ? error : null)
            .AddFontiAgent(InfrastructureServices.CreateServiceTransport)
            .AddFontiAdapters()
            .AddScoped<RecordFixtureHandler>()
            .AddScoped<TestAdapterHandler>()
            .AddScoped<MapSourceHandler>()
            .AddScoped<GenerateAdapterHandler>()
            .AddScoped<RunJobHandler>()
            .AddScoped<EventSelection>()
            .AddScoped<DiscoverSourcesHandler>()
            .AddScoped<AutoApprover>()
            .AddScoped<ApproveSourceHandler>()
            .AddScoped<RejectSourceHandler>()
            .AddScoped<RetireSourceHandler>()
            .AddScoped<SetSettingHandler>()
            .AddScoped<ListProfilesHandler>();
        replace?.Invoke(registered);
        services = registered.BuildServiceProvider(validateScopes: true);
        services.GetRequiredService<DataFolder>().Create();
        services.GetRequiredService<IEventFiles>().Sweep();
        await services.GetRequiredService<ProfileFiles>().InstallAsync(cancellationToken);
        await using var scope = Scope();
        await scope.ServiceProvider.GetRequiredService<CatalogMigrator>().MigrateAsync(cancellationToken);
        await services.GetRequiredService<KnownSecrets>().MaskAsync(cancellationToken);
    }

    public AsyncServiceScope Scope() => Services.CreateAsyncScope();

    public ILogger Log(string name) => Services.GetRequiredService<ILoggerFactory>().CreateLogger(name);

    /// <summary>Prints a problem on standard error, with secrets masked.</summary>
    public void WriteError(string message) => error.WriteLine(Clean(message));

    /// <summary>Prints the result as text or, with --json, as one JSON document (L2-037).</summary>
    public void Write(bool json, object value, string text) =>
        output.WriteLine(Clean(json ? JsonSerializer.Serialize(value, JsonFormat) : text));

    public async ValueTask DisposeAsync()
    {
        if (services is not null)
        {
            await services.DisposeAsync();
        }
    }

    /// <summary>
    /// Masks secrets, and removes the control characters with which text from a web page could
    /// change what the terminal shows (L2-028).
    /// </summary>
    private string Clean(string text)
    {
        var printable = string.Concat(text.Where(c => !char.IsControl(c) || c is '\n' or '\r' or '\t'));
        return services?.GetRequiredService<SecretMasker>().Mask(printable) ?? printable;
    }
}
