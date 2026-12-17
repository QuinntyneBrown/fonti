using System.Diagnostics.Tracing;

namespace Fonti.Application.Adapters;

/// <summary>
/// Notices a request that an adapter makes past the client it was given (L2-011). .NET reports
/// every HTTP request, connection and name lookup on the thread that makes it, so only the
/// adapter under test is seen.
/// </summary>
internal sealed class NetworkWatch : EventListener
{
    private static readonly string[] Sources = ["System.Net.Http", "System.Net.Sockets", "System.Net.NameResolution"];
    private static readonly string[] Starts = ["RequestStart", "ConnectStart", "ResolutionStart"];
    private static readonly AsyncLocal<Seen?> Current = new();
    private static readonly Lazy<NetworkWatch> Instance = new(() => new NetworkWatch());

    /// <summary>Watches the code that runs in this async flow until the result is disposed.</summary>
    public static Seen Begin()
    {
        _ = Instance.Value;
        var seen = new Seen();
        Current.Value = seen;
        return seen;
    }

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (Sources.Contains(eventSource.Name))
        {
            EnableEvents(eventSource, EventLevel.Informational);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (Current.Value is { Watching: true } seen && Starts.Contains(eventData.EventName))
        {
            seen.Request = true;
        }
    }

    public sealed class Seen : IDisposable
    {
        public bool Watching { get; private set; } = true;

        public bool Request { get; set; }

        public void Dispose() => Watching = false;
    }
}
