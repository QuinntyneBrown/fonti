using Fonti.Application.Campaigns;
using Fonti.Application.Runs;
using Microsoft.Extensions.Logging;

namespace Fonti.Infrastructure.Http;

/// <summary>Logs every request that is sent and counts it for its run (L2-036).</summary>
public sealed partial class RequestLogHandler(ILogger<RequestLogHandler> log, TimeProvider clock) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RunScope.Current?.CountRequest();
        UsageMeter.Current?.CountRequest();
        var started = clock.GetTimestamp();
        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            Answered(request.Method, request.RequestUri?.AbsoluteUri, (int)response.StatusCode, Elapsed(started));
            return response;
        }
        catch (Exception failure)
        {
            Unanswered(request.Method, request.RequestUri?.AbsoluteUri, failure.GetType().Name, Elapsed(started));
            throw;
        }
    }

    private long Elapsed(long started) => (long)clock.GetElapsedTime(started).TotalMilliseconds;

    [LoggerMessage(LogLevel.Information, "{Method} {Url} {Status} in {Duration} ms")]
    private partial void Answered(HttpMethod method, string? url, int status, long duration);

    [LoggerMessage(LogLevel.Warning, "{Method} {Url} {Failure} after {Duration} ms")]
    private partial void Unanswered(HttpMethod method, string? url, string failure, long duration);
}
