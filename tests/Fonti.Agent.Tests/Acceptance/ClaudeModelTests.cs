// Acceptance Test
// Traces to: L2-004, L2-027, L2-031
// Description: the language model is asked with the model and key from the settings, its searches
// and answers are read, and its errors become messages the owner can act on.

using System.Net;
using System.Text;
using System.Text.Json;
using Fonti.Agent.Claude;
using Fonti.Application.Discovery;
using Fonti.Application.Secrets;
using Fonti.Application.Settings;
using Fonti.Domain.Secrets;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fonti.Agent.Tests.Acceptance;

public class ClaudeModelTests
{
    private static readonly ModelQuestion Question = new("Judge the page.", """{"page":"text"}""", """{"type":"object"}""");

    private readonly FakeService service = new();

    [Fact]
    public async Task A_question_is_sent_with_the_model_key_and_schema_and_its_answer_is_read()
    {
        service.Answers(Reply("end_turn", new { type = "text", text = """{"useful":true}""" }));

        var answer = await Model().AskAsync(Question, default);

        Assert.True(answer!.Value.GetProperty("useful").GetBoolean());
        var (request, body) = Assert.Single(service.Requests);
        Assert.Equal("Bearer not-a-real-key", request.Headers.Authorization!.ToString());
        Assert.Equal("claude-test-model", body.GetProperty("model").GetString());
        Assert.Equal("Judge the page.", body.GetProperty("system").GetString());
        Assert.Equal("""{"page":"text"}""", body.GetProperty("messages")[0].GetProperty("content").GetString());
        Assert.Equal("object", body.GetProperty("output_config").GetProperty("format").GetProperty("schema").GetProperty("type").GetString());
    }

    [Theory]
    [InlineData("refusal", "")]
    [InlineData("max_tokens", "{\"useful\":")]
    [InlineData("end_turn", "not JSON")]
    public async Task A_page_the_model_cannot_judge_gives_no_answer(string stop, string text)
    {
        service.Answers(Reply(stop, new { type = "text", text }));

        Assert.Null(await Model().AskAsync(Question, default));
    }

    [Fact]
    public async Task Every_result_of_every_search_is_read_also_after_a_pause()
    {
        service.Answers(Reply("pause_turn", Search("a"), Results("a", "https://one.example/", "https://two.example/")))
            .Answers(Reply("end_turn", Search("b"), Results("b", "https://three.example/"), new { type = "text", text = "Done" }));

        var hits = await Model().SearchAsync(Question, 3, default);

        Assert.Equal(["https://one.example/", "https://two.example/", "https://three.example/"], hits.Select(h => h.Url.AbsoluteUri));
        var tool = service.Requests[0].Body.GetProperty("tools")[0];
        Assert.Equal(("web_search", 3, "direct"), (tool.GetProperty("name").GetString(), tool.GetProperty("max_uses").GetInt32(), tool.GetProperty("allowed_callers")[0].GetString()));
        var resumed = service.Requests[1].Body.GetProperty("messages");
        Assert.Equal((2, "assistant"), (resumed.GetArrayLength(), resumed[1].GetProperty("role").GetString()));
        Assert.Equal("sealed", resumed[1].GetProperty("content")[1].GetProperty("content")[0].GetProperty("encrypted_content").GetString());
    }

    [Fact]
    public async Task A_search_that_fails_is_an_error()
    {
        service.Answers(Reply("end_turn", Search("a"), new { type = "web_search_tool_result", tool_use_id = "srvtoolu_a", content = new { type = "web_search_tool_result_error", error_code = "unavailable" } }));

        var failure = await Assert.ThrowsAsync<ModelException>(() => Model().SearchAsync(Question, 3, default));

        Assert.Contains("unavailable", failure.Message);
    }

    [Theory]
    [InlineData(400, "invalid_request_error", "answered 400")]
    [InlineData(401, "authentication_error", "did not accept the key in TEST_KEY")]
    [InlineData(404, "not_found_error", "no language model named claude-test-model")]
    public async Task An_error_says_what_to_do(int status, string type, string expected)
    {
        service.Answers(JsonSerializer.Serialize(new { type = "error", error = new { type, message = "Something is wrong" } }), status);

        var failure = await Assert.ThrowsAsync<ModelException>(() => Model().AskAsync(Question, default));

        Assert.Contains(expected, failure.Message);
        Assert.DoesNotContain("not-a-real-key", failure.Message);
    }

    [Fact]
    public async Task A_discovery_limit_passes_through()
    {
        service.Failure = new DiscoveryLimitException();

        await Assert.ThrowsAsync<DiscoveryLimitException>(() => Model().AskAsync(Question, default));
    }

    [Fact]
    public async Task Being_stopped_while_the_model_thinks_is_not_a_model_error()
    {
        using var stop = new CancellationTokenSource();
        service.OnRequest = stop.Cancel;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Model().AskAsync(Question, stop.Token));
    }

    private ClaudeModel Model() => new(new Settings(), new Keys(), new HttpClient(service), NullLogger<ClaudeModel>.Instance);

    private static object Search(string id) => new { type = "server_tool_use", id = $"srvtoolu_{id}", name = "web_search", input = new { query = "events" }, caller = new { type = "direct" } };

    private static object Results(string id, params string[] urls) => new
    {
        type = "web_search_tool_result",
        tool_use_id = $"srvtoolu_{id}",
        caller = new { type = "direct" },
        content = urls.Select(url => new { type = "web_search_result", url, title = "Events", encrypted_content = "sealed", page_age = (string?)null }),
    };

    private static string Reply(string stop, params object[] content) => JsonSerializer.Serialize(new
    {
        id = "msg_1", type = "message", role = "assistant", model = "claude-test-model", content, stop_reason = stop, stop_sequence = (string?)null,
        usage = new { input_tokens = 10, output_tokens = 5 },
    });

    private sealed class Settings : ISettingsStore
    {
        public Task<FontiSettings> LoadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new FontiSettings { Model = "claude-test-model", ModelKeyEnv = "TEST_KEY" });

        public Task SaveAsync(FontiSettings settings, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Keys : ISecretResolver
    {
        public string Resolve(SecretRef secret) => secret.Name == "TEST_KEY" ? "not-a-real-key" : throw new InvalidOperationException();
    }

    private sealed class FakeService : HttpMessageHandler
    {
        private readonly Queue<(string Body, int Status)> answers = [];

        public List<(HttpRequestMessage Request, JsonElement Body)> Requests { get; } = [];

        public Exception? Failure { get; set; }

        public Action OnRequest { get; set; } = () => { };

        public FakeService Answers(string body, int status = 200)
        {
            answers.Enqueue((body, status));
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            OnRequest();
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add((request, JsonSerializer.Deserialize<JsonElement>(await request.Content!.ReadAsStringAsync(cancellationToken))));
            var (body, status) = answers.Dequeue();
            return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
