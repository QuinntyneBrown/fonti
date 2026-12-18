using Fonti.Application;
using Fonti.Application.Adapters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Fonti.Api;

/// <summary>
/// Adapters being generated for the web interface, one at a time for each source, so that the page
/// can show each step as it starts and can be closed while generation carries on (L2-013).
/// </summary>
public sealed class AdapterGenerations(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime)
{
    private readonly Dictionary<string, Generation> generations = new(StringComparer.Ordinal);
    private readonly Lock gate = new();

    /// <summary>The source's latest generation, running or done.</summary>
    public Generation? Find(string sourceId)
    {
        lock (gate)
        {
            return generations.GetValueOrDefault(sourceId);
        }
    }

    /// <summary>Starts generating an adapter, unless one is already being generated for the source.</summary>
    public Generation Start(string sourceId)
    {
        lock (gate)
        {
            if (generations.GetValueOrDefault(sourceId) is { Running: true } running)
            {
                return running;
            }

            var generation = new Generation();
            generation.Completion = Task.Run(() => RunAsync(sourceId, generation));
            generations[sourceId] = generation;
            return generation;
        }
    }

    private async Task RunAsync(string sourceId, Generation generation)
    {
        await using var scope = scopes.CreateAsyncScope();
        try
        {
            generation.Result = await scope.ServiceProvider.GetRequiredService<GenerateAdapterHandler>()
                .HandleAsync(sourceId, lifetime.ApplicationStopping, generation);
        }
        catch (FontiException problem)
        {
            generation.Error = problem.Message;
        }
        catch (OperationCanceledException)
        {
            generation.Error = "Fonti stopped before the adapter was done.";
        }
    }
}

/// <summary>One adapter being generated. It reports each step as it starts.</summary>
public sealed class Generation : IProgress<GenerationStep>
{
    private volatile StepBox? step;

    /// <summary>The step that started last, or null before the first.</summary>
    public GenerationStep? Step => step?.Value;

    public bool Running => !Completion.IsCompleted;

    public Task Completion { get; internal set; } = Task.CompletedTask;

    public GeneratedAdapter? Result { get; internal set; }

    /// <summary>Why it stopped before the agent could try, such as a source that isn't approved.</summary>
    public string? Error { get; internal set; }

    public void Report(GenerationStep value) => step = new StepBox(value);

    private sealed record StepBox(GenerationStep Value);
}
