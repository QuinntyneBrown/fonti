using Fonti.Adapters;
using Fonti.Agent;
using Fonti.Application.Campaigns;
using Fonti.Application.Fetching;
using Fonti.Application.Imports;
using Fonti.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fonti.Cli.Tests.Acceptance;

/// <summary>
/// A data folder for one test, named by FONTI_HOME, so that no test reaches the real ~/.fonti.
/// The folder does not exist until a command creates it. The catalog, the web and the language model are fakes.
/// </summary>
internal sealed class TemporaryHome : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"fonti-test-{Guid.NewGuid():N}");

    public FakeCatalog Catalog { get; } = new();

    public FakeSites Sites { get; } = new();

    public FakeLanguageModel Model { get; } = new();

    public MovableClock Clock { get; } = new();

    public FakeImportTargets Imports { get; } = new();

    /// <summary>The server fonti serve runs on: in memory, so that no test opens a port.</summary>
    public FakeWebServer Server { get; } = new();

    /// <summary>The browser fonti serve opens, which only records the link.</summary>
    public FakeBrowser Browser { get; } = new();

    /// <summary>Other replacements the test makes.</summary>
    public Action<IServiceCollection>? More { get; set; }

    /// <summary>When set, campaigns run these steps instead of discovery.</summary>
    public FakeCampaignSteps? Steps { get; set; }

    /// <summary>Adapters the command has besides Fonti's own. One for the same type of source takes its place.</summary>
    public List<IAdapter> Adapters { get; } = [];

    public string Config => System.IO.Path.Combine(Path, "config.json");

    /// <summary>Other environment variables the command sees. It sees none of the real ones.</summary>
    public Dictionary<string, string> Variables { get; } = [];

    public string? Variable(string name) => name == "FONTI_HOME" ? Path : Variables.GetValueOrDefault(name);

    public void Replace(IServiceCollection services)
    {
        Catalog.Replace(services);
        services.Replace(ServiceDescriptor.Singleton<IPoliteHttpClient>(Sites));
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
        services.Replace(ServiceDescriptor.Singleton<ILanguageModel>(Model));
        services.Replace(ServiceDescriptor.Singleton<IImportTargets>(Imports));
        if (Steps is not null)
        {
            services.Replace(ServiceDescriptor.Scoped<ICampaignStep>(_ => Steps));
        }
        foreach (var adapter in Adapters)
        {
            services.AddSingleton(adapter);
        }

        services.Replace(ServiceDescriptor.Singleton<IBrowser>(Browser));
        services.Replace(ServiceDescriptor.Singleton<Microsoft.AspNetCore.Hosting.Server.IServer>(Server.For));
        More?.Invoke(services);
    }

    public void Dispose()
    {
        Server.Dispose();
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
