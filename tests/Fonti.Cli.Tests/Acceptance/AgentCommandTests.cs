// Acceptance Test
// Traces to: L2-092, L2-094
// Description: fonti agent connects to fonti serve with the agent token, reports its heartbeat with
// what it found of Claude Code, takes each job when told or within 5 seconds, has Claude Code answer
// it and reports the answer, or the reason it failed, and goes on with the next. Without the token
// it says to start fonti serve. Ctrl+C stops it.

using System.Collections.Concurrent;
using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fonti.Cli.Tests.Acceptance;

public sealed class AgentCommandTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly TemporaryHome home = new();
    private readonly FakeAgentHub hub = new();
    private readonly FakeClaude claude = new();

    public AgentCommandTests()
    {
        home.More = services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IAgentHubFactory>(hub));
            services.Replace(ServiceDescriptor.Singleton<IAgentCliRunner>(claude));
        };
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(Path.Combine(home.Path, "agent-token"), "the-agent-token\n");
    }

    public void Dispose() => home.Dispose();

    [Fact]
    public async Task It_connects_with_the_token_and_reports_its_heartbeat_with_what_it_found_of_claude()
    {
        var result = await AgentAsync(() => hub.Beat.Task.WaitAsync(Patience), "--server", "https://fonti.local");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal((new Uri("https://fonti.local/api/hub"), "the-agent-token"), (hub.Address, hub.Token));
        Assert.Equal(new AgentReport(true, "/Users/owner/.local/bin/claude", "2.1.353 (Claude Code)", null), hub.Heartbeats.First());
        Assert.Contains("fonti agent is connected to https://fonti.local", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_job_it_is_told_of_is_answered_by_claude_and_the_answer_reported()
    {
        await AgentAsync(async () =>
        {
            await hub.Beat.Task.WaitAsync(Patience);
            hub.Queue(Work("agent_0001"));
            await hub.Reported.Task.WaitAsync(Patience);
        });

        Assert.Equal(["agent_0001"], claude.Ran.Select(w => w.Id));
        Assert.Equal(("agent_0001", "{\"events\":true}", 120L), hub.Completed.Single());
        Assert.Equal(TimeSpan.FromSeconds(300), claude.Timeouts.Single());
    }

    [Fact]
    public async Task A_job_it_is_not_told_of_is_taken_within_5_seconds()
    {
        await AgentAsync(async () =>
        {
            await hub.Beat.Task.WaitAsync(Patience);
            hub.Queue(Work("agent_0001"), tell: false);
            await hub.Claims.Task.WaitAsync(Patience);
            await Every5SecondsUntil(hub.Reported.Task);
        });

        Assert.Equal("agent_0001", hub.Completed.Single().Id);
    }

    [Fact]
    public async Task A_job_that_fails_is_reported_with_its_reason_and_the_next_is_taken()
    {
        claude.Answers["agent_0001"] = AgentAnswer.Failed("Claude Code took longer than 300 seconds.");
        claude.Throws["agent_0002"] = new InvalidOperationException("The process could not start.");

        await AgentAsync(async () =>
        {
            await hub.Beat.Task.WaitAsync(Patience);
            hub.Queue(Work("agent_0001"), Work("agent_0002"), Work("agent_0003"));
            await hub.Done(3).WaitAsync(Patience);
        }, "--timeout", "45");

        Assert.Equal(
            [("agent_0001", "Claude Code took longer than 300 seconds."), ("agent_0002", "The agent could not run Claude Code: The process could not start.")],
            hub.Failed);
        Assert.Equal("agent_0003", hub.Completed.Single().Id);
        Assert.All(claude.Timeouts, timeout => Assert.Equal(TimeSpan.FromSeconds(45), timeout));
    }

    [Fact]
    public async Task Its_heartbeat_names_the_job_it_is_running()
    {
        claude.Hold = new TaskCompletionSource();
        await AgentAsync(async () =>
        {
            await hub.Beat.Task.WaitAsync(Patience);
            hub.Queue(Work("agent_0001"));
            await claude.Started.Task.WaitAsync(Patience);
            var beats = hub.Heartbeats.Count;
            home.Clock.Advance(TimeSpan.FromSeconds(10));
            await hub.BeatsReach(beats + 1).WaitAsync(Patience);
            claude.Hold.SetResult();
            await hub.Reported.Task.WaitAsync(Patience);
        });

        Assert.Contains(hub.Heartbeats, beat => beat.CurrentJob == "agent_0001");
    }

    [Fact]
    public async Task Without_claude_it_still_connects_says_so_and_fails_each_job()
    {
        claude.Probe = new ClaudeProbe(false, null, null);
        claude.Answers["agent_0001"] = AgentAnswer.Failed("Claude Code is not installed.");

        var result = await AgentAsync(async () =>
        {
            await hub.Beat.Task.WaitAsync(Patience);
            hub.Queue(Work("agent_0001"));
            await hub.Reported.Task.WaitAsync(Patience);
        });

        Assert.Equal(new AgentReport(false, null, null, null), hub.Heartbeats.First());
        Assert.Equal(("agent_0001", "Claude Code is not installed."), hub.Failed.Single());
        Assert.Contains("Claude Code was not found", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Until_fonti_serve_answers_it_says_why_once_and_tries_again_every_5_seconds()
    {
        hub.Refusals = 2;

        var result = await AgentAsync(async () =>
        {
            await Every5SecondsUntil(hub.Beat.Task);
        }, "--server", "https://fonti.local");

        Assert.Equal(1, result.Error.Split("could not be reached").Length - 1);
        Assert.True(hub.Attempts >= 3);
        Assert.Contains("fonti serve could not be reached at https://fonti.local/: Connection refused Trying again every 5 seconds.", result.Error, StringComparison.Ordinal);
        Assert.Contains("fonti agent is connected", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_the_agent_token_it_says_to_start_fonti_serve()
    {
        File.Delete(Path.Combine(home.Path, "agent-token"));

        var result = CliRunner.Run(home, "agent");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("There is no agent token. Start fonti serve first, which makes it.", result.Error, StringComparison.Ordinal);
    }

    private static AgentWork Work(string id) =>
        new(id, AgentJobKind.Ask, "Judge the page", "{\"page\":\"Story time\"}", "{\"type\":\"object\"}", AgentTools.None, "claude-sonnet-5-5");

    /// <summary>Moves the clock on 5 seconds at a time until <paramref name="done"/>, however soon the agent sets its timer.</summary>
    private async Task Every5SecondsUntil(Task done)
    {
        for (var step = 0; !done.IsCompleted; step++)
        {
            Assert.True(step < 10_000, "It did not happen within 5-second steps.");
            await home.Clock.TimerSetAtLeast(TimeSpan.FromSeconds(5)).WaitAsync(Patience);
            home.Clock.Advance(TimeSpan.FromSeconds(5));
            await Task.Yield();
        }
    }

    private async Task<CliResult> AgentAsync(Func<Task> whileRunning, params string[] options)
    {
        using var stop = new CancellationTokenSource();
        var running = Task.Run(() => CliRunner.Run(home, stop.Token, ["agent", .. options]));
        await Task.WhenAny(hub.Started.Task, running).WaitAsync(Patience);
        Assert.False(running.IsCompleted, running.IsCompleted ? running.Result.Error : null);
        await whileRunning();
        await stop.CancelAsync();
        return await running.WaitAsync(Patience);
    }

    /// <summary>fonti serve's hub as the agent sees it, in memory.</summary>
    private sealed class FakeAgentHub : IAgentHubFactory, IAgentHub
    {
        private readonly ConcurrentQueue<AgentWork> queued = new();
        private int done;

        public event Action? JobAvailable;

        public Uri? Address { get; private set; }

        public string? Token { get; private set; }

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Beat { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Done when the agent has asked for a job and found none.</summary>
        public TaskCompletionSource Claims { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Reported { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ConcurrentQueue<AgentReport> Heartbeats { get; } = new();

        public List<(string Id, string Json, long Tokens)> Completed { get; } = [];

        public List<(string Id, string Reason)> Failed { get; } = [];

        public IAgentHub Create(Uri address, string token)
        {
            Address = address;
            Token = token;
            return this;
        }

        /// <summary>How many times connecting fails, as when fonti serve is restarting.</summary>
        public int Refusals { get; set; }

        private int tries;

        public int Attempts => Volatile.Read(ref tries);

        public async Task Tried(int count)
        {
            while (Volatile.Read(ref tries) < count)
            {
                await Task.Yield();
            }
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            Started.TrySetResult();
            return Interlocked.Increment(ref tries) <= Refusals
                ? Task.FromException(new HttpRequestException("Connection refused"))
                : Task.CompletedTask;
        }

        public void Queue(params AgentWork[] work) => Queue(work, tell: true);

        public void Queue(AgentWork work, bool tell)
        {
            Queue([work], tell);
        }

        public async Task Done(int count)
        {
            while (Volatile.Read(ref done) < count)
            {
                await Task.Yield();
            }
        }

        public async Task BeatsReach(int count)
        {
            while (Heartbeats.Count < count)
            {
                await Task.Yield();
            }
        }

        public Task<AgentWork?> ClaimNextAsync(CancellationToken cancellationToken)
        {
            var found = queued.TryDequeue(out var work);
            if (!found)
            {
                Claims.TrySetResult();
            }

            return Task.FromResult(found ? work : null);
        }

        public Task CompleteAsync(string id, string json, long tokens, CancellationToken cancellationToken)
        {
            lock (Completed)
            {
                Completed.Add((id, json, tokens));
            }

            Ended();
            return Task.CompletedTask;
        }

        public Task FailAsync(string id, string reason, CancellationToken cancellationToken)
        {
            lock (Failed)
            {
                Failed.Add((id, reason));
            }

            Ended();
            return Task.CompletedTask;
        }

        public Task HeartbeatAsync(AgentReport report, CancellationToken cancellationToken)
        {
            Heartbeats.Enqueue(report);
            Beat.TrySetResult();
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private void Queue(AgentWork[] work, bool tell)
        {
            foreach (var one in work)
            {
                queued.Enqueue(one);
            }

            if (tell)
            {
                JobAvailable?.Invoke();
            }
        }

        private void Ended()
        {
            Interlocked.Increment(ref done);
            Reported.TrySetResult();
        }
    }

    /// <summary>Claude Code, which answers every job with {"events":true} unless told otherwise.</summary>
    private sealed class FakeClaude : IAgentCliRunner
    {
        public ClaudeProbe Probe { get; set; } = new(true, "/Users/owner/.local/bin/claude", "2.1.353 (Claude Code)");

        public ConcurrentDictionary<string, AgentAnswer> Answers { get; } = new();

        public ConcurrentDictionary<string, Exception> Throws { get; } = new();

        public ConcurrentQueue<AgentWork> Ran { get; } = new();

        public ConcurrentQueue<TimeSpan> Timeouts { get; } = new();

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>When set, each job waits for it.</summary>
        public TaskCompletionSource? Hold { get; set; }

        public Task<ClaudeProbe> ProbeAsync(CancellationToken cancellationToken) => Task.FromResult(Probe);

        public async Task<AgentAnswer> RunAsync(AgentWork work, TimeSpan timeout, CancellationToken cancellationToken)
        {
            Ran.Enqueue(work);
            Timeouts.Enqueue(timeout);
            Started.TrySetResult();
            if (Hold is { } hold)
            {
                await hold.Task.WaitAsync(cancellationToken);
            }

            return Throws.TryGetValue(work.Id, out var problem)
                ? throw problem
                : Answers.GetValueOrDefault(work.Id) ?? AgentAnswer.Answered("{\"events\":true}", 120);
        }
    }
}
