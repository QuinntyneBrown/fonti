using Fonti.Application.Profiles;
using Fonti.Application.Runs;
using Fonti.Application.Settings;
using Fonti.Application.Sources;
using Fonti.Domain.Runs;
using Fonti.Domain.Sources;
using Microsoft.Extensions.Logging;

namespace Fonti.Application.Discovery;

/// <summary>Finds sources for a free-text topic or for a profile.</summary>
public sealed record DiscoverSources
{
    public const int MostRequests = 1_000;
    public const int MostMinutes = 60;

    public string? Topic { get; init; }

    public string? ProfileId { get; init; }

    /// <summary>The most new candidates to add.</summary>
    public int Limit { get; init; } = 50;

    public int MaxRequests { get; init; } = 200;

    public int MaxMinutes { get; init; } = 15;

    /// <summary>With a profile: only this search, as one step of a campaign does, instead of the profile's whole plan.</summary>
    public DiscoverySearch? Search { get; init; }
}

/// <summary>What a discovery did. It is complete as far as it goes, also when the run failed.</summary>
public sealed record DiscoveryReport(
    Topic Topic, Run Run, IReadOnlyList<Source> Added, IReadOnlyList<Source> AlreadyKnown, IReadOnlyList<Finding> Rejected, bool LimitReached);

/// <summary>Runs one discovery and saves each candidate as it is found (L2-001 to L2-004).</summary>
public sealed partial class DiscoverSourcesHandler(
    IDiscoveryAgent agent, IProfileStore profiles, ISettingsStore settings, ISourceStore sources, AutoApprover approver,
    RunRecorder recorder, TimeProvider clock, ILogger<DiscoverSourcesHandler> log)
{
    public async Task<DiscoveryReport> HandleAsync(DiscoverSources command, CancellationToken cancellationToken)
    {
        Check(command);
        var brief = command.ProfileId is { } id
            ? DiscoveryBrief.For(await profiles.LoadAsync(id, cancellationToken)) is var planned && command.Search is { } search
                ? planned with { Searches = [search] }
                : planned
            : DiscoveryBrief.For(TopicNamed(command.Topic));

        // Asked here, so that no search is paid for when no page could be read.
        if ((await settings.LoadAsync(cancellationToken)).Contact is null)
        {
            throw new ContactRequiredException();
        }

        List<Source> added = [];
        List<Source> known = [];
        List<Finding> rejected = [];
        var limitReached = false;
        var run = await recorder.RecordAsync(new RunSubject(RunKind.Discovery, null, brief.Topic.Slug), async (scope, stopping) =>
        {
            var time = TimeSpan.FromMinutes(command.MaxMinutes);
            scope.Budget = new DiscoveryBudget(command.MaxRequests, time, clock);
            using var late = new CancellationTokenSource(time, clock);
            using var either = CancellationTokenSource.CreateLinkedTokenSource(stopping, late.Token);
            try
            {
                await foreach (var finding in agent.DiscoverAsync(brief, either.Token))
                {
                    var saved = finding.Source is { } found ? await sources.SaveAsync(found, brief.Topic, stopping) : null;
                    if (finding.Rejection is { } reason)
                    {
                        Rejected(finding.Url, reason);
                        rejected.Add(finding);
                        continue;
                    }

                    (saved!.Added ? added : known).Add(saved.Source);
                    if (saved.Added && brief.Profile is { AutoApprove: true } profile)
                    {
                        added[^1] = await approver.ReviewAsync(saved.Source, profile, either.Token);
                    }

                    if (added.Count == command.Limit)
                    {
                        break;
                    }
                }
            }
            catch (Exception stop) when (stop is DiscoveryLimitException || (stop is OperationCanceledException && late.IsCancellationRequested && !stopping.IsCancellationRequested))
            {
                limitReached = true;
            }

            return new RunOutcome(added.Count);
        }, cancellationToken);
        return new DiscoveryReport(brief.Topic, run, added, known, rejected, limitReached);
    }

    private static void Check(DiscoverSources command)
    {
        if (command is { ProfileId: not null, Topic: not null })
        {
            throw new InvalidInputException("Give a topic or a profile, not both.");
        }

        if (command.Limit < 1)
        {
            throw new InvalidInputException("The limit must be at least 1.");
        }

        if (command.MaxRequests is < 1 or > DiscoverSources.MostRequests)
        {
            throw new InvalidInputException("The most requests must be from 1 to 1000.");
        }

        if (command.MaxMinutes is < 1 or > DiscoverSources.MostMinutes)
        {
            throw new InvalidInputException("The most minutes must be from 1 to 60.");
        }
    }

    /// <summary>The topic a free-text name gives, or why it gives none (L2-001, L2-006).</summary>
    internal static Topic TopicNamed(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new InvalidInputException("Give a topic of 1 to 200 characters.");
        }

        try
        {
            return Topic.Named(name);
        }
        catch (ArgumentException)
        {
            throw new InvalidInputException("Give a topic with at least one letter from A to Z or digit.");
        }
    }

    [LoggerMessage(LogLevel.Information, "Rejected {Url}: {Reason}")]
    private partial void Rejected(Uri url, string reason);
}
