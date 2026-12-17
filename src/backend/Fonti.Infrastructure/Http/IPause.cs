namespace Fonti.Infrastructure.Http;

/// <summary>Waits between requests.</summary>
public interface IPause
{
    Task WaitAsync(TimeSpan time, CancellationToken cancellationToken);
}

public sealed class Pause : IPause
{
    public Task WaitAsync(TimeSpan time, CancellationToken cancellationToken) => Task.Delay(time, cancellationToken);
}
