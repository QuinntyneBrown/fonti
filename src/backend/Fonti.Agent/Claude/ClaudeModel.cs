using Fonti.Application.Campaigns;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Fonti.Application.Secrets;
using Fonti.Application.Settings;
using Fonti.Domain.Secrets;
using Microsoft.Extensions.Logging;

namespace Fonti.Agent.Claude;

/// <summary>Asks Claude, with the model and the key that the settings name.</summary>
public sealed partial class ClaudeModel(ISettingsStore settingsStore, ISecretResolver secrets, HttpClient http, ILogger<ClaudeModel> log) : ILanguageModel
{
    private const int MaxTokens = 16_000;

    /// <summary>The API pauses a long search, to be taken up again.</summary>
    private const int MostTurns = 5;

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(ModelQuestion question, int searches, CancellationToken cancellationToken)
    {
        List<SearchHit> hits = [];
        string? problem = null;
        List<MessageParam> messages = [new UserMessageParam { Content = question.Data }];
        for (var turn = 0; turn < MostTurns; turn++)
        {
            // Called directly, so that the answer holds every result and not only those the model quotes.
            var answer = await SendAsync(new MessageCreateParams
            {
                Model = string.Empty,
                MaxTokens = MaxTokens,
                System = question.Instructions,
                Messages = messages,
                Tools = [new ToolUnion(new WebSearchTool20260318 { MaxUses = searches, AllowedCallers = [WebSearchTool20260318AllowedCaller.Direct] })],
                OutputConfig = new OutputConfig { Effort = Effort.Low },
            }, cancellationToken);
            foreach (var block in answer.Content)
            {
                if (!block.TryPickWebSearchToolResult(out var result))
                {
                    continue;
                }

                if (result.Content.TryPickWebSearchResultBlocks(out var found))
                {
                    hits.AddRange(found.Where(f => Uri.TryCreate(f.Url, UriKind.Absolute, out _)).Select(f => new SearchHit(new Uri(f.Url), f.Title)));
                }
                else if (result.Content.TryPickError(out var error))
                {
                    problem = error.ErrorCode.Raw();
                }
            }

            if (answer.StopReason?.Raw() != "pause_turn")
            {
                break;
            }

            messages.Add(new AssistantMessageParam { Content = answer.Content.Select(b => new ContentBlockParam(b.Json)).ToList() });
        }

        return hits.Count == 0 && problem is not null ? throw new ModelException($"The web search failed: {problem}.") : hits;
    }

    public async Task<JsonElement?> AskAsync(ModelQuestion question, CancellationToken cancellationToken)
    {
        var answer = await SendAsync(new MessageCreateParams
        {
            Model = string.Empty,
            MaxTokens = MaxTokens,
            System = question.Instructions,
            Messages = [new UserMessageParam { Content = question.Data }],
            OutputConfig = new OutputConfig
            {
                Effort = question.Hard ? Effort.High : Effort.Low,
                Format = new JsonOutputFormat { Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(question.Schema!)! },
            },
        }, cancellationToken);

        // A page can make the model decline or run on. That says something about the page, not the model.
        if (answer.StopReason?.Raw() != "end_turn")
        {
            Unfinished(answer.StopReason?.Raw());
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<JsonElement>(string.Concat(answer.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text)));
        }
        catch (JsonException)
        {
            Unfinished("invalid JSON");
            return null;
        }
    }

    private async Task<Message> SendAsync(MessageCreateParams question, CancellationToken cancellationToken)
    {
        UsageMeter.Current?.BeforeQuestion();
        var settings = await settingsStore.LoadAsync(cancellationToken);
        var client = new AnthropicClient { ApiKey = secrets.Resolve(new SecretRef(settings.ModelKeyEnv)), HttpClient = http };
        try
        {
            var answer = await client.Messages.Create(question with { Model = settings.Model }, cancellationToken);
            Answered(settings.Model, answer.Usage.InputTokens, answer.Usage.OutputTokens, answer.Usage.ServerToolUse?.WebSearchRequests ?? 0);
            UsageMeter.Current?.CountTokens(answer.Usage.InputTokens + answer.Usage.OutputTokens);
            return answer;
        }
        catch (AnthropicUnauthorizedException failure)
        {
            throw new ModelException($"The language model did not accept the key in {settings.ModelKeyEnv}.", failure);
        }
        catch (AnthropicNotFoundException failure)
        {
            throw new ModelException($"There is no language model named {settings.Model}. Choose one with: fonti config set model <name>", failure);
        }
        catch (AnthropicApiException failure)
        {
            throw new ModelException($"The language model answered {(int)failure.StatusCode}: {failure.Message}", failure);
        }
        catch (AnthropicException failure)
        {
            throw new ModelException($"The language model could not be reached: {failure.Message}", failure);
        }
    }

    [LoggerMessage(LogLevel.Information, "{Model} used {Input} input and {Output} output tokens and {Searches} web searches")]
    private partial void Answered(string model, long input, long output, long searches);

    [LoggerMessage(LogLevel.Warning, "The language model gave no answer: {Reason}")]
    private partial void Unfinished(string? reason);
}
