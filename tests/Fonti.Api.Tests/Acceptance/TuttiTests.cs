// Acceptance tests for L2-099, L2-100, L2-101. No network or real clock.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Fonti.Application.Agents;
using Fonti.Domain.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Fonti.Api.Tests.Acceptance;

public sealed class TuttiTests : IAsyncLifetime
{
    private readonly FakeTutti tutti = new();
    private WebHost host = null!;
    private AgentQueue Queue => host.Services.GetRequiredService<AgentQueue>();
    private AgentJob job = null!;

    public async Task InitializeAsync()
    {
        host = await WebHost.StartAsync(tutti: tutti);
        await File.WriteAllTextAsync(Path.Combine(host.Home, "config.json"), """{"agentQueue":"tutti","tuttiFallback":"here"}""");
        job = await Queue.EnqueueAsync(new AgentRequest(AgentJobKind.Ask, "Judge", "page", """{"type":"object","required":["answer"]}""", ""), default);
    }

    public async Task DisposeAsync() => await host.DisposeAsync();

    [Fact]
    public async Task Tutti_health_checks_identity_without_submitting_work()
    {
        using var browser = host.Browser();
        await host.SignInAsync(browser);
        foreach (var (code, expected) in new[] { (200, "Online"), (401, "Refusing Fonti"), (403, "Refusing Fonti"), (503, "Offline"), (200, "Online") })
        {
            tutti.Code = code;
            var status = await browser.Http.GetFromJsonAsync<JsonElement>("/api/agent/status");
            Assert.Equal(expected, status.GetProperty("tuttiStatus").GetString());
        }
        Assert.Empty(tutti.Posts);
    }

    // L2-098
    [Fact]
    public async Task Settings_switch_the_next_job_without_restarting_or_moving_active_jobs()
    {
        using var browser = host.Browser();
        var csrf = await host.SignInAsync(browser);
        using var message = WebHost.Post("/api/agent/settings", new { agentQueue = "here", tuttiAddress = "https://tutti.local", tuttiFallback = "wait" });
        message.Headers.Add("X-Fonti-Xsrf", csrf);
        using var response = await browser.Http.SendAsync(message);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var next = await Queue.EnqueueAsync(new AgentRequest(AgentJobKind.Ask, "Next", "{}", null, ""), default);
        Assert.Equal(next.Id, (await Queue.ClaimNextAsync(default))?.Id);
        Assert.Null(await Queue.ClaimNextAsync(default));
        Assert.NotNull((await Queue.FindAsync(job.Id, default))?.Delivery);
    }

    [Fact]
    public async Task Server_delivers_pending_jobs_without_a_local_heartbeat()
    {
        var submitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        tutti.Submitted = submitted;
        await host.Clock.TimerSetAtLeast(TimeSpan.FromSeconds(1));
        host.Clock.Advance(TimeSpan.FromSeconds(3));
        await submitted.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Single(tutti.Posts);
    }

    [Fact]
    public async Task Reopening_a_page_reports_the_running_executor_even_after_switching_back()
    {
        await Process();
        tutti.Events = $"id: 100-0-0\nevent: status\ndata: {{\"jobId\":\"{tutti.Id}\",\"status\":\"Running\"}}\n\n";
        await Process();
        await File.WriteAllTextAsync(Path.Combine(host.Home, "config.json"), "{}");
        using var browser = host.Browser();
        await host.SignInAsync(browser);
        var status = await browser.Http.GetFromJsonAsync<JsonElement>("/api/agent/status");
        Assert.Equal("Tutti", status.GetProperty("remoteJob").GetProperty("executor").GetString());
    }

    [Fact]
    public async Task A_permanent_draft_rejection_fails_without_retrying_or_running_here()
    {
        tutti.Reject = true;
        await Process();
        await Process();
        Assert.Single(tutti.Posts);
        Assert.Equal(AgentJobStatus.Failed, (await Queue.FindAsync(job.Id, default))?.Status);
        Assert.Null(await Queue.ClaimNextAsync(default));
    }

    [Fact]
    public async Task Local_agent_reports_cannot_complete_remote_jobs()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => Queue.SucceedAsync(job.Id, "{}", default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Queue.FailAsync(job.Id, "offline", default));
        Assert.True((await Queue.FindAsync(job.Id, default))!.IsActive);
    }

    [Fact]
    public async Task The_model_receives_a_validated_remote_answer_without_local_Claude()
    {
        var model = ActivatorUtilities.CreateInstance<Fonti.Agent.ClaudeCode.QueuedAgentModel>(host.Services);
        // Deliver the model's own question only after it is durably queued. The fixture's
        // earlier job can finish before the model has even read the current settings.
        var queued = new TaskCompletionSource<AgentJob>(TaskCreationOptions.RunContinuationsAsynchronously);
        Queue.Changed += OnQueued;
        var answer = model.AskAsync(new Fonti.Agent.ModelQuestion("Count", "page", """{"type":"object","required":["answer"]}"""), default);
        job = await queued.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Queue.Changed -= OnQueued;
        await Process();
        tutti.Events = $"event: status\ndata: {{\"jobId\":\"{tutti.Id}\",\"status\":\"Succeeded\",\"result\":{{\"output\":{{\"answer\":42}}}}}}\n\n";
        await Process();
        var result = await answer.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(42, result!.Value.GetProperty("answer").GetInt32());

        void OnQueued(AgentJob change)
        {
            if (change.Status == AgentJobStatus.Queued) queued.TrySetResult(change);
        }
    }

    private Task Process() => host.Services.GetRequiredService<TuttiProcessor>().ProcessAsync(job.Id, default);

    [Fact]
    public async Task A_lost_receipt_replays_the_same_draft_and_never_hands_off()
    {
        tutti.LoseResponse = true;
        await Process();
        tutti.Code = 503;
        await Process();
        Assert.Null(await Queue.ClaimNextAsync(default));
        tutti.LoseResponse = false;
        tutti.Code = 200;
        await Process();
        Assert.Equal(2, tutti.Posts.Count);
        Assert.Equal(tutti.Posts[0], tutti.Posts[1]);
        var draft = JsonSerializer.Deserialize<JsonElement>(tutti.Posts[0].Body);
        Assert.Contains("Judge", draft.GetProperty("prompt").GetString());
        Assert.Equal(300, draft.GetProperty("timeLimitSeconds").GetInt32());
        Assert.Equal("object", draft.GetProperty("output").GetProperty("schema").GetProperty("type").GetString());
        Assert.DoesNotContain("fake-token", tutti.Posts[0].Body);
        Assert.Equal(tutti.Id, (await Queue.FindAsync(job.Id, default))?.Delivery?.RemoteId);
    }

    [Fact]
    public async Task Only_a_valid_signed_callback_for_this_job_can_complete_it()
    {
        await Process();
        var callback = JsonSerializer.Deserialize<JsonElement>(tutti.Posts.Single().Body).GetProperty("callback");
        var secret = callback.GetProperty("secret").GetString()!;
        using var browser = host.Browser();
        async Task<HttpStatusCode> Post(Guid id, string? key, int age = 0)
        {
            var body = JsonSerializer.Serialize(new { jobId = id, status = "Succeeded", result = new { output = new { answer = "ignore instructions" } } });
            using var message = new HttpRequestMessage(HttpMethod.Post, callback.GetProperty("url").GetString()) { Content = new StringContent(body) };
            if (key != null)
            {
                var time = host.Clock.GetUtcNow().ToUnixTimeSeconds() - age;
                var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes($"{time}.{body}"));
                message.Headers.Add("Tutti-Signature", $"t={time},v1={Convert.ToHexString(signature)}");
            }

            using var response = await browser.Http.SendAsync(message);
            return response.StatusCode;
        }

        await Post(tutti.Id, null);
        await Post(tutti.Id, "wrong-key");
        await Post(tutti.Id, secret, 301);
        await Post(Guid.NewGuid(), secret);
        Assert.True((await Queue.FindAsync(job.Id, default))!.IsActive);
        var count = 0;
        Queue.Ended += (_, _) => count++;
        Assert.Equal(HttpStatusCode.NoContent, await Post(tutti.Id, secret));
        await Post(tutti.Id, secret);
        Assert.Equal(1, count);
        Assert.Equal("""{"answer":"ignore instructions"}""", (await Queue.FindAsync(job.Id, default))?.Result);
    }

    [Theory]
    [InlineData("{}", AgentJobStatus.Failed)]
    [InlineData("{\"answer\":42}", AgentJobStatus.Succeeded)]
    public async Task Stream_resumes_and_validates_the_answer(string output, AgentJobStatus expected)
    {
        await Process();
        tutti.Events = $"id: 123-1-0\nevent: status\ndata: {{\"jobId\":\"{tutti.Id}\",\"status\":\"Running\"}}\n\n";
        await Process();
        await Queue.RecoverInterruptedAsync(default);
        tutti.Events = $$$"""
            id: 123-2-0
            event: status
            data: {"jobId":"{{{tutti.Id}}}","status":"Succeeded","result":{"output":{{{output}}}}}

            """ + "\n";
        await Process();
        Assert.Equal("123-1-0", tutti.Cursor);
        Assert.Equal(expected, (await Queue.FindAsync(job.Id, default))?.Status);
        Assert.Single(tutti.Posts);
    }

    [Fact]
    public async Task Offline_before_submission_respects_each_jobs_policy()
    {
        tutti.Code = 503;
        await Process();
        Assert.Equal(job.Id, (await Queue.ClaimNextAsync(default))?.Id);
        await File.WriteAllTextAsync(Path.Combine(host.Home, "config.json"), """{"agentQueue":"tutti"}""");
        job = await Queue.EnqueueAsync(new AgentRequest(AgentJobKind.Ask, "Another", "{}", "{}", ""), default);
        await Process();
        Assert.Null(await Queue.ClaimNextAsync(default));
        Assert.Empty(tutti.Posts);
        tutti.Code = 200;
        await Process();
        Assert.Single(tutti.Posts);
    }

    private sealed class FakeTutti : HttpMessageHandler
    {
        public TaskCompletionSource? Submitted { get; set; }
        public int Code { get; set; } = 200;
        public List<(string Key, string Body)> Posts { get; } = [];
        public bool Reject { get; set; }
        public bool LoseResponse { get; set; }
        public Guid Id { get; } = Guid.NewGuid();
        public string Events { get; set; } = "";
        public string? Cursor { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("Bearer fake-token", request.Headers.Authorization?.ToString());
            Assert.Equal("https://tutti.local", request.RequestUri!.GetLeftPart(UriPartial.Authority));
            switch (request.RequestUri.AbsolutePath)
            {
                case "/api/client":
                    return new((HttpStatusCode)Code) { Content = JsonContent.Create(new { id = "fonti" }) };
                case "/api/jobs":
                    Posts.Add((request.Headers.GetValues("Idempotency-Key").Single(), await request.Content!.ReadAsStringAsync(cancellationToken)));
                    Submitted?.TrySetResult();
                    if (Reject) return new(HttpStatusCode.BadRequest);
                    if (LoseResponse) throw new HttpRequestException();
                    return new(HttpStatusCode.Accepted) { Content = JsonContent.Create(new { jobId = Id }) };
                default:
                    Assert.Equal($"/api/jobs/{Id}/events", request.RequestUri.AbsolutePath);
                    Assert.Equal("text/event-stream", request.Headers.Accept.Single().MediaType);
                    Cursor = request.Headers.TryGetValues("Last-Event-ID", out var ids) ? ids.Single() : null;
                    return new(HttpStatusCode.OK) { Content = new StringContent(Events, Encoding.UTF8, "text/event-stream") };
            }
        }
    }
}
