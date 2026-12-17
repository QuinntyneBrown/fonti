using System.Text.Json;
using Fonti.Application;

namespace Fonti.Agent;

/// <summary>The language model chosen in the settings.</summary>
public interface ILanguageModel
{
    /// <summary>Has the model search the web, and gives every result its searches returned.</summary>
    /// <param name="question">What to search for. It has no schema.</param>
    /// <param name="searches">The most searches it may make.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <exception cref="ModelException">The model failed or could not be reached.</exception>
    Task<IReadOnlyList<SearchHit>> SearchAsync(ModelQuestion question, int searches, CancellationToken cancellationToken);

    /// <summary>The model's answer in the question's schema, or null if it declined or did not finish.</summary>
    /// <exception cref="ModelException">The model failed or could not be reached.</exception>
    Task<JsonElement?> AskAsync(ModelQuestion question, CancellationToken cancellationToken);
}

/// <param name="Instructions">What Fonti tells the model to do. It never holds text from the web.</param>
/// <param name="Data">A JSON document with everything the instructions are about, text from the web included.</param>
/// <param name="Schema">The JSON Schema of the answer.</param>
public sealed record ModelQuestion(string Instructions, string Data, string? Schema = null)
{
    /// <summary>The model should think harder than it does to judge a page, as it must to write code.</summary>
    public bool Hard { get; init; }
}

/// <summary>A page that a web search found.</summary>
public sealed record SearchHit(Uri Url, string Title);

/// <summary>The language model failed, so discovery cannot go on (L2-004).</summary>
public sealed class ModelException(string message, Exception? cause = null) : FontiException(message, cause);
