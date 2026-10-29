using Rag.Pipeline.Generation;
using Rag.Pipeline.Prompting;
using Rag.Pipeline.Retrieval;
using Rag.Pipeline.VectorStore;

namespace Rag.Pipeline;

public sealed record Answer(
    string Text, IReadOnlyList<ScoredChunk> Sources);

/// <summary>Online side: retrieve, build the prompt,
/// call the LLM. Each step is a separate class.</summary>
public sealed class QueryPipeline(
    Retriever retriever,
    PromptBuilder prompts,
    AnswerGenerator generator)
{
    public async Task<Answer> AskAsync(
        string question, CancellationToken ct = default)
    {
        var ranked = await retriever.RetrieveAsync(question, ct);
        if (ranked.Count == 0)
            return new(PromptBuilder.NoAnswer, []); // no LLM call

        var prompt = prompts.Build(question, ranked);
        var text = await generator.GenerateAsync(
            prompt.Messages, ct);
        return new(text, prompt.Sources);
    }
}
