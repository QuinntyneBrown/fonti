using Fonti.Application.Adapters;
using Fonti.Domain.Sources;

namespace Fonti.Application.Sources;

/// <summary>Approves a source. The verdict is needed once, if the source has terms of use.</summary>
public sealed record ApproveSource(string Id, TermsVerdict? Terms);

/// <summary>Lets a source run (L2-009, L2-025).</summary>
public sealed class ApproveSourceHandler(ISourceStore sources, IAdapters adapters, TimeProvider clock)
{
    /// <exception cref="InvalidInputException">The source cannot be approved. A verdict that was given is kept all the same.</exception>
    public Task<Source> HandleAsync(ApproveSource command, CancellationToken cancellationToken) =>
        sources.ReviewAsync(command.Id, source => source.Approve(command.Terms, clock.GetUtcNow()) ?? source.UseAdapter(adapters.For(source)?.Id), cancellationToken);
}

/// <summary>Keeps a source from running and from being proposed again.</summary>
public sealed record RejectSource(string Id, string? Reason);

/// <summary>Rejects a source for the reason the owner gives (L2-009).</summary>
public sealed class RejectSourceHandler(ISourceStore sources, TimeProvider clock)
{
    public Task<Source> HandleAsync(RejectSource command, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(command.Reason)
            ? throw new InvalidInputException("Give a reason for rejecting this source.")
            : sources.ReviewAsync(command.Id, source => source.Reject(command.Reason.Trim(), clock.GetUtcNow()), cancellationToken);
}

/// <summary>Stops an approved source for good.</summary>
public sealed record RetireSource(string Id);

/// <summary>Retires a source and keeps its history (L2-009).</summary>
public sealed class RetireSourceHandler(ISourceStore sources, TimeProvider clock)
{
    public Task<Source> HandleAsync(RetireSource command, CancellationToken cancellationToken) =>
        sources.ReviewAsync(command.Id, source => source.Retire(clock.GetUtcNow()), cancellationToken);
}

internal static class SourceReview
{
    /// <summary>Saves what the review changed, and reports a refusal as invalid input.</summary>
    public static async Task<Source> ReviewAsync(
        this ISourceStore sources, string id, Func<Source, string?> review, CancellationToken cancellationToken)
    {
        string? refusal = null;
        var source = await sources.ChangeAsync(id, found => refusal = review(found), cancellationToken) ?? throw new SourceNotFoundException();
        return refusal is null ? source : throw new InvalidInputException(refusal);
    }
}
