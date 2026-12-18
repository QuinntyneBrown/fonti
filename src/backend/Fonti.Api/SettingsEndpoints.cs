using Fonti.Application;
using Fonti.Application.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Fonti.Api;

/// <summary>The Settings screen: read config.json and save it by the rules of fonti config set (L2-061, L2-024, L2-046).</summary>
public static class SettingsEndpoints
{
    /// <summary>The models the Settings screen offers, besides the one set.</summary>
    public static readonly IReadOnlyList<string> Models = ["claude-sonnet-5-5", "claude-opus-5-5", "claude-haiku-5-5"];

    public static void Map(WebApplication app)
    {
        app.MapGet("/api/settings", async (ISettingsStore store, WebOptions options, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Json(View(await store.LoadAsync(cancellationToken), options));
            }
            catch (FontiException problem)
            {
                // config.json can't be read or holds a value that is not accepted; the file is left as it is.
                return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        });

        app.MapPost("/api/settings", async (
            SettingsBody body, SaveSettingsHandler save, WebOptions options, CancellationToken cancellationToken) =>
        {
            try
            {
                return Results.Json(View(await save.HandleAsync(body.Values(), cancellationToken), options));
            }
            catch (InvalidSettingsException problem)
            {
                return Results.Problem(
                    title: problem.Errors.Count == 1 ? "1 thing to fix" : $"{problem.Errors.Count} things to fix",
                    statusCode: StatusCodes.Status400BadRequest,
                    extensions: new Dictionary<string, object?> { ["errors"] = problem.Errors });
            }
            catch (FontiException problem)
            {
                return Results.Problem(title: problem.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        });
    }

    private static SettingsView View(FontiSettings settings, WebOptions options) => new(
        settings.Contact, settings.DelaySeconds, settings.MaxRequestsPerDay, settings.Model,
        [.. Models.Contains(settings.Model) ? Models : Models.Prepend(settings.Model)],
        settings.ModelKeyEnv, settings.MaxTokensPerDay, $"Fonti/{string.Join('.', options.Version.Split('.').Take(2))}", options.Shown("config.json"), options.Shown(),
        options.Address);
}

/// <summary>What the Settings screen shows.</summary>
/// <param name="UserAgent">What every request says before the contact, such as Fonti/0.1, as the User-Agent header says.</param>
/// <param name="File">Where they are kept, such as ~/.fonti/config.json.</param>
/// <param name="DataFolder">Such as ~/.fonti.</param>
/// <param name="Address">Where the web interface listens, such as 127.0.0.1:4590.</param>
public sealed record SettingsView(
    string? Contact, double DelaySeconds, int MaxRequestsPerDay, string Model, IReadOnlyList<string> Models, string ModelKeyEnv,
    int MaxTokensPerDay, string UserAgent, string File, string DataFolder, string Address);

/// <summary>The settings the Settings screen saves, as the owner typed them; each is checked by its rule.</summary>
public sealed record SettingsBody(string Contact, string DelaySeconds, string MaxRequestsPerDay, string Model, string MaxTokensPerDay)
{
    public IReadOnlyDictionary<string, string> Values() => new Dictionary<string, string>
    {
        ["contact"] = Contact ?? "",
        ["delay"] = DelaySeconds ?? "",
        ["max-requests-per-day"] = MaxRequestsPerDay ?? "",
        ["model"] = Model ?? "",
        ["max-tokens-per-day"] = MaxTokensPerDay ?? "",
    };
}
