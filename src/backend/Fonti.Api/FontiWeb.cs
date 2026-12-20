using Fonti.Api.Pages;
using Fonti.Api.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fonti.Api;

/// <summary>Builds the local web interface: the API, the built pages and the checks that guard them (L2-051, L2-052).</summary>
public static class FontiWeb
{
    /// <summary>How long Ctrl+C waits for jobs and campaigns to reach a checkpoint (L2-051).</summary>
    public static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(30);

    /// <param name="register">Adds Fonti's services, the worker's, and in tests their fakes.</param>
    public static WebApplication Build(WebOptions options, Action<IServiceCollection> register)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        builder.Logging.ClearProviders();

        // Loopback only, as the owner chose it: never every address (L2-027).
        builder.WebHost.UseUrls(options.Listens);
        if (options.Certificate is { } certificate)
        {
            // The slim builder leaves HTTPS out until it is asked for.
            builder.WebHost.UseKestrelHttpsConfiguration();
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.ConfigureHttpsDefaults(https => https.ServerCertificate = certificate));
        }

        builder.Services.Configure<HostOptions>(host => host.ShutdownTimeout = ShutdownTimeout);
        builder.Services.AddSingleton(options);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<WebSession>();
        builder.Services.AddSingleton<AgentToken>();
        builder.Services.AddHostedService(provider => provider.GetRequiredService<AgentToken>());
        builder.Services.AddSingleton<AppPages>();
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<AdapterGenerations>();
        builder.Services.ConfigureHttpJsonOptions(json =>
            json.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase)));
        register(builder.Services);
        builder.Services.AddHostedService<AgentRecovery>();
        builder.Services.AddSingleton<TuttiProcessor>();
        builder.Services.AddHostedService<TuttiWorker>();
        builder.Services.AddSignalR().AddJsonProtocol(json =>
            json.PayloadSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase)));
        builder.Services.AddHostedService<Live.LiveChanges>();

        var app = builder.Build();
        app.UseMiddleware<SecurityHeaders>();
        app.UseMiddleware<HostCheck>();
        app.UseMiddleware<ServerErrors>();
        app.UseMiddleware<RequestGuard>();
        app.UseWebSockets();
        app.MapHub<Live.FontiHub>(Live.FontiHub.Path);
        SessionEndpoints.Map(app);
        LiveEndpoints.Map(app);
        SourceEndpoints.Map(app);
        SourceActionEndpoints.Map(app);
        SourceManagementEndpoints.Map(app);
        TagEndpoints.Map(app);
        JobEndpoints.Map(app);
        AgentEndpoints.Map(app);
        CampaignEndpoints.Map(app);
        ProfileEndpoints.Map(app);
        SettingsEndpoints.Map(app);
        app.Map("/api/{**rest}", () => Results.Problem(statusCode: 404, title: "Fonti has no such address."));
        app.MapFallback("/{**path}", async (HttpContext context, AppPages pages) => await pages.ServeAsync(context));
        return app;
    }
}
