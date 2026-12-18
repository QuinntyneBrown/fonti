using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Fonti.Api.Security;

/// <summary>
/// Turns a fault into a 500 with a short reference to find it in the day's log. The page shows the
/// reference, never the exception.
/// </summary>
public sealed partial class ServerErrors(RequestDelegate next, WebOptions options, TimeProvider clock, ILogger<ServerErrors> log)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception problem) when (!context.RequestAborted.IsCancellationRequested && !context.Response.HasStarted)
        {
            var reference = $"F-500-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(2))}";
            Failed(log, reference, context.Request.Method, context.Request.Path, problem);
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            var day = clock.GetLocalNow().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Fonti hit an error",
                status = 500,
                reference,
                log = Path.Combine(options.Logs, $"fonti-{day}.log"),
            });
        }
    }

    [LoggerMessage(LogLevel.Error, "{Reference}: {Method} {Path} failed")]
    private static partial void Failed(ILogger log, string reference, string method, string path, Exception problem);
}
