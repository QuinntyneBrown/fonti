using Fonti.Application.Fetching;

namespace Fonti.Infrastructure.Http;

/// <summary>Reads a whole body within its limits: in memory while it is small, then in a temporary file (L2-029, L2-032).</summary>
internal static class BodyReader
{
    private const int InMemory = 4 * 1024 * 1024;

    public static async Task<Stream> ReadAsync(HttpContent content, long maxBytes, TimeSpan idle, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > maxBytes)
        {
            throw TooLarge(maxBytes);
        }

        using var stalled = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stalled.CancelAfter(idle);
        await using var source = await content.ReadAsStreamAsync(stalled.Token);
        Stream body = new MemoryStream();
        try
        {
            var buffer = new byte[81_920];
            while (true)
            {
                stalled.CancelAfter(idle);
                var read = await source.ReadAsync(buffer, stalled.Token);
                if (read == 0)
                {
                    body.Position = 0;
                    return body;
                }

                if (body.Length + read > maxBytes)
                {
                    throw TooLarge(maxBytes);
                }

                if (body is MemoryStream small && body.Length + read > InMemory)
                {
                    body = TemporaryFile();
                    small.Position = 0;
                    await small.CopyToAsync(body, cancellationToken);
                }

                await body.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }
        catch
        {
            await body.DisposeAsync();
            throw;
        }
    }

    private static FileStream TemporaryFile() => new(
        Path.Combine(Path.GetTempPath(), $"fonti-{Guid.NewGuid():N}.tmp"),
        new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.ReadWrite,
            Options = FileOptions.DeleteOnClose | FileOptions.Asynchronous,
        });

    private static FetchException TooLarge(long maxBytes)
    {
        var megabytes = maxBytes / (1024 * 1024);
        return new FetchException(FetchFailure.TooLarge, $"The response is larger than {(megabytes >= 1024 ? "1 GB" : $"{megabytes} MB")}.");
    }
}
