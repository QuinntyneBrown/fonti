using System.Globalization;
using Fonti.Domain.Secrets;

namespace Fonti.Domain.Sources;

/// <summary>A place on the web that publishes data, kept in the catalog.</summary>
public sealed class Source(string name, Uri entryUrl, SourceType type)
{
    public const string TermsForbidIt = "This source's terms forbid automated access.";

    /// <summary>How <see cref="RobotsVerdict"/> starts when robots.txt lets the source be read.</summary>
    public const string RobotsAllow = "Allows ";

    /// <summary>The adapter of a source whose adapter the agent wrote (L2-013).</summary>
    public const string GeneratedAdapter = "generated";

    public const int DefaultMaxSize = 50;
    public const int LargestMaxSize = 1024;

    private const string Prefix = "src_";

    private readonly List<Topic> topics = [];
    private readonly List<SampleItem> sample = [];
    private List<string> approvalRules = [];
    private SortedDictionary<string, string> mapping = new(StringComparer.Ordinal);

    /// <summary>Counted up by the catalog, so that two sources found at the same time never share an ID.</summary>
    public int Number { get; private set; }

    public string Id => $"{Prefix}{Number:0000}";

    public string Name { get; private set; } = name;

    public Uri EntryUrl { get; private set; } = entryUrl;

    /// <summary>The form of the address that finds duplicates (L2-007).</summary>
    public string CanonicalUrl { get; private set; } = UrlNormalizer.Canonicalize(entryUrl);

    public SourceType Type { get; private set; } = type;

    public SourceState State { get; private set; } = SourceState.Proposed;

    public DateTimeOffset? ApprovedAt { get; private set; }

    public ApprovedBy? ApprovedBy { get; private set; }

    /// <summary>The rules it passed, if it was approved by rule (L2-048).</summary>
    public IReadOnlyList<string> ApprovalRules => approvalRules;

    /// <summary>Why automatic approval left it to the owner, until the owner decides.</summary>
    public string? WaitsBecause { get; private set; }

    public DateTimeOffset? RejectedAt { get; private set; }

    /// <summary>Why it was rejected, if it was.</summary>
    public string? RejectedReason { get; private set; }

    public DateTimeOffset? RetiredAt { get; private set; }

    /// <summary>The ID of the adapter that reads it, once it is approved (L2-012).</summary>
    public string? Adapter { get; private set; }

    /// <summary>When its adapter last passed its test against the current fixture. Null until then (L2-014).</summary>
    public DateTimeOffset? AdapterTestedAt { get; private set; }

    /// <summary>What the owner told its adapter about the source, such as where the items are (L2-012).</summary>
    public IReadOnlyDictionary<string, string> Mapping => mapping;

    /// <summary>The shortest interval a source may run on (L2-018).</summary>
    public static readonly TimeSpan ShortestInterval = TimeSpan.FromMinutes(15);

    /// <summary>How often the source runs, in minutes, or null if it runs only when asked (L2-018).</summary>
    public int? EveryMinutes { get; private set; }

    public TimeSpan? Every => EveryMinutes is { } minutes ? TimeSpan.FromMinutes(minutes) : null;

    /// <summary>When the last job, of any result, started. A dry run does not count.</summary>
    public DateTimeOffset? LastRunAt { get; private set; }

    /// <summary>When the last job that succeeded, with or without new events, started.</summary>
    public DateTimeOffset? LastSucceededAt { get; private set; }

    /// <summary>
    /// When a scheduled source is next due: its interval after it last succeeded, but never sooner
    /// than 15 minutes after its last try, so that a failing source is not tried again at once.
    /// </summary>
    public DateTimeOffset? NextRunAt => Every is not { } every ? null
        : new[] { LastSucceededAt + every, LastRunAt + ShortestInterval }.Max() ?? DateTimeOffset.MinValue;

    /// <summary>Whether the worker or fonti run --due should run the source now (L2-018).</summary>
    public bool IsDue(DateTimeOffset now) => State == SourceState.Approved && !NeedsAttention && NextRunAt is { } next && next <= now;

    /// <summary>Sets how often the source runs, or stops its schedule with null.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The interval is shorter than 15 minutes.</exception>
    public void Schedule(TimeSpan? every) =>
        EveryMinutes = every is not { } interval ? null
            : interval >= ShortestInterval ? (int)interval.TotalMinutes
            : throw new ArgumentOutOfRangeException(nameof(every), "The interval must be at least 15 minutes.");

    /// <summary>Why the source needs the owner's attention, or null. Batches skip it until it is cleared (L2-035).</summary>
    public string? Attention { get; private set; }

    public DateTimeOffset? AttentionSince { get; private set; }

    public bool NeedsAttention => Attention is not null;

    /// <summary>Failed jobs since the last one that succeeded.</summary>
    public int FailuresInARow { get; private set; }

    /// <summary>Successful complete jobs that returned items since the last one that returned none.</summary>
    public int RunsWithItemsInARow { get; private set; }

    /// <summary>Records that a job ran, and marks the source if the job shows it has stopped working (L2-035, L2-026).</summary>
    public void Ran(JobRun run)
    {
        LastRunAt = run.StartedAt;
        if (run.Challenged)
        {
            NeedAttention(SourceHealth.Challenged, run.StartedAt);
        }

        if (!run.Succeeded)
        {
            if (++FailuresInARow >= SourceHealth.FailuresAllowed)
            {
                NeedAttention(SourceHealth.Failing, run.StartedAt);
            }

            return;
        }

        LastSucceededAt = run.StartedAt;
        FailuresInARow = 0;
        if (SourceHealth.UnreadableShare(run) is { } share)
        {
            NeedAttention($"{share}% of items could not be read", run.StartedAt);
        }

        if (!run.Complete)
        {
            return;
        }

        if (run.Items > 0)
        {
            RunsWithItemsInARow++;
            return;
        }

        if (RunsWithItemsInARow >= SourceHealth.GoodRunsBeforeEmpty)
        {
            NeedAttention(SourceHealth.NoItems, run.StartedAt);
        }

        RunsWithItemsInARow = 0;
    }

    /// <summary>The owner has looked at the source: batches run it again, and its counts start afresh.</summary>
    /// <returns>False if it did not need attention.</returns>
    public bool ClearAttention()
    {
        var needed = NeedsAttention;
        Attention = null;
        AttentionSince = null;
        FailuresInARow = 0;
        RunsWithItemsInARow = 0;
        return needed;
    }

    /// <summary>A campaign could not set the source up, so nothing collects from it until the owner looks (L2-047).</summary>
    public void CouldNotSetUp(string why, DateTimeOffset at) => NeedAttention($"{SourceHealth.NotSetUp}: {why}", at);

    private void NeedAttention(string reason, DateTimeOffset at)
    {
        if (Attention is null)
        {
            Attention = reason;
            AttentionSince = at;
        }
    }

    /// <summary>Where the adapter's last successful run stopped, which the next run gets (L2-019).</summary>
    public string? Cursor { get; private set; }

    /// <summary>The ETag and Last-Modified that each address answered with in the last successful run, by address (L2-019).</summary>
    public IReadOnlyDictionary<string, PageVersion> Versions { get; private set; } = new Dictionary<string, PageVersion>();

    /// <summary>A fingerprint of each event the source last gave, by external ID, so that an unchanged event is not written again (L2-017).</summary>
    public IReadOnlyDictionary<string, string> Fingerprints { get; private set; } = new Dictionary<string, string>();

    /// <summary>The largest response to read from it, in MB, if the owner raised it (L2-029).</summary>
    public int? MaxSize { get; private set; }

    public long MaxBytes => (long)(MaxSize ?? DefaultMaxSize) << 20;

    public string? Description { get; init; }

    /// <summary>Why the agent included it.</summary>
    public string? Reason { get; init; }

    public SourceAccess Access { get; init; }

    public Uri? TermsUrl { get; init; }

    /// <summary>What its terms say, or null if nobody has said yet.</summary>
    public TermsVerdict? Terms { get; private set; }

    /// <summary>The sentence of its terms that the agent based the verdict on.</summary>
    public string? TermsQuote { get; private set; }

    /// <summary>What robots.txt says about the entry address, in words.</summary>
    public string? RobotsVerdict { get; init; }

    /// <summary>The limit that the source's documentation gives, in its words.</summary>
    public string? RateLimit { get; init; }

    /// <summary>The page that links to this feed, if that is how it was found (L2-007).</summary>
    public Uri? Origin { get; init; }

    /// <summary>Up to 5 items from one live request.</summary>
    public IReadOnlyList<SampleItem> Sample
    {
        get => sample;
        init => sample = [.. value];
    }

    public DateTimeOffset? SampledAt { get; init; }

    /// <summary>Why there is no sample, when that is not a fault of the source (L2-003).</summary>
    public string? SampleNote => Access == SourceAccess.ApiKey && SampledAt is null ? "Needs an API key to sample" : null;

    /// <summary>A source can belong to several topics (L2-006).</summary>
    public IReadOnlyList<Topic> Topics => topics;

    /// <summary>The environment variable that holds this source's API key, if it needs one.</summary>
    public SecretRef? ApiKey { get; private set; }

    /// <summary>The number in an ID such as src_0001, or null if it is not one.</summary>
    public static int? NumberIn(string id) =>
        id.StartsWith(Prefix, StringComparison.Ordinal)
        && int.TryParse(id.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && id == $"{Prefix}{number:0000}"
            ? number
            : null;

    /// <summary>Returns false if the source is already in the topic.</summary>
    public bool AddTo(Topic topic)
    {
        if (topics.Any(t => t.Slug == topic.Slug))
        {
            return false;
        }

        topics.Add(topic);
        return true;
    }

    /// <summary>
    /// Lets the source run, or says why it may not. A verdict that is given is kept either way, so
    /// the owner can also say later that the terms of an approved source forbid it.
    /// </summary>
    /// <returns>Why it was refused, or null if it is approved.</returns>
    public string? Approve(TermsVerdict? terms, DateTimeOffset at)
    {
        if (State is SourceState.Rejected or SourceState.Retired)
        {
            return $"Only a proposed source can be approved. {ThisOneIs}";
        }

        if (terms is not null && terms != Terms)
        {
            Terms = terms;
            TermsQuote = null;
        }

        if (Terms is null && TermsUrl is not null)
        {
            return $"Say what its terms of use say about automated access, with --terms allows, silent or forbids. Read them at {TermsUrl}";
        }

        if (Terms == TermsVerdict.Forbids)
        {
            return TermsForbidIt;
        }

        if (State != SourceState.Approved)
        {
            Approve(Sources.ApprovedBy.Owner, at);
        }

        return null;
    }

    /// <summary>Keeps the agent's verdict, unless there is one already: the owner's counts for more.</summary>
    public void RecordTerms(TermsReading reading)
    {
        if (Terms is null)
        {
            Terms = reading.Verdict;
            TermsQuote = reading.Sentence;
        }
    }

    /// <summary>Approves a proposed source that passed every rule, or records why it waits for the owner (L2-048).</summary>
    public void ReviewByRule(ApprovalDecision decision, DateTimeOffset at)
    {
        if (State != SourceState.Proposed)
        {
            return;
        }

        if (decision.Approves)
        {
            Approve(Sources.ApprovedBy.Rule, at);
            approvalRules = [.. decision.Rules.Select(rule => rule.Words)];
        }
        else
        {
            WaitsBecause = decision.Failures;
        }
    }

    /// <returns>Why it was refused, or null if it is rejected.</returns>
    public string? Reject(string reason, DateTimeOffset at)
    {
        if (State is not (SourceState.Proposed or SourceState.Approved))
        {
            return $"Only a proposed or approved source can be rejected. {ThisOneIs}";
        }

        State = SourceState.Rejected;
        RejectedReason = reason;
        RejectedAt = at;
        WaitsBecause = null;
        return null;
    }

    /// <returns>Why it was refused, or null if it is retired.</returns>
    public string? Retire(DateTimeOffset at)
    {
        if (State != SourceState.Approved)
        {
            return $"Only an approved source can be retired. {ThisOneIs}";
        }

        State = SourceState.Retired;
        RetiredAt = at;
        return null;
    }

    public void UseApiKey(SecretRef? apiKey) => ApiKey = apiKey;

    /// <summary>A new adapter needs a new test.</summary>
    /// <returns>Null, so that it can follow a review that says nothing.</returns>
    public string? UseAdapter(string? adapter)
    {
        if (adapter != Adapter)
        {
            Adapter = adapter;
            AdapterTestedAt = null;
        }

        return null;
    }

    /// <summary>A new fixture needs a new test.</summary>
    public void RecordedFixture(string adapter)
    {
        UseAdapter(adapter);
        AdapterTestedAt = null;
    }

    /// <summary>What a successful run leaves for the next one (L2-017, L2-019).</summary>
    public void Remember(string? cursor, IReadOnlyDictionary<string, PageVersion> versions, IReadOnlyDictionary<string, string> fingerprints)
    {
        Cursor = cursor;
        Versions = new Dictionary<string, PageVersion>(versions);
        Fingerprints = new Dictionary<string, string>(fingerprints);
    }

    /// <summary>Sets each field, or removes it if its value is empty. A new mapping needs a new test.</summary>
    public void Map(IReadOnlyDictionary<string, string> fields)
    {
        foreach (var (name, value) in fields)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                mapping.Remove(name);
            }
            else
            {
                mapping[name] = value.Trim();
            }
        }

        AdapterTestedAt = null;
    }

    public void TestedAdapter(bool passed, DateTimeOffset at) => AdapterTestedAt = passed ? at : null;

    public void LimitSize(int megabytes) =>
        MaxSize = megabytes is >= 1 and <= LargestMaxSize ? megabytes : throw new ArgumentOutOfRangeException(nameof(megabytes));

    private void Approve(ApprovedBy by, DateTimeOffset at)
    {
        State = SourceState.Approved;
        ApprovedAt = at;
        ApprovedBy = by;
        WaitsBecause = null;
    }

    private string ThisOneIs => $"This one is {State.ToString().ToLowerInvariant()}.";
}
