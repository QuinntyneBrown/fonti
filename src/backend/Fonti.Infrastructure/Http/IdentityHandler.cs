using Fonti.Application.Settings;

namespace Fonti.Infrastructure.Http;

/// <summary>Identifies Fonti and its owner on every request, and sends none until a contact is set (L2-024).</summary>
public sealed class IdentityHandler(ISettingsStore settings) : DelegatingHandler
{
    private static readonly string Version = typeof(IdentityHandler).Assembly.GetName().Version!.ToString(2);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var contact = (await settings.LoadAsync(cancellationToken)).Contact ?? throw new ContactRequiredException();
        request.Headers.UserAgent.Clear();
        request.Headers.UserAgent.ParseAdd($"Fonti/{Version} (+{contact})");
        return await base.SendAsync(request, cancellationToken);
    }
}
