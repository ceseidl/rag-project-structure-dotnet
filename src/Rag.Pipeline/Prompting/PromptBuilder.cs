using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Rag.Pipeline.VectorStore;

namespace Rag.Pipeline.Prompting;

public sealed record Prompt(
    IReadOnlyList<ChatMessage> Messages,
    IReadOnlyList<ScoredChunk> Sources);

/// <summary>The prompt is code: versioned, reviewed and
/// tested like any other code.</summary>
public sealed class PromptBuilder(
    IOptions<PromptOptions> options)
{
    public const string NoAnswer = "I don't know.";

    public const string System = """
        Answer using only the sources in <sources>.
        Cite each fact as [n]. If the sources do not
        contain the answer, reply exactly: I don't know.
        """;

    public Prompt Build(
        string question, IReadOnlyList<ScoredChunk> ranked)
    {
        var budget = options.Value.MaxContextChars;
        var used = new List<ScoredChunk>();
        var context = new StringBuilder();
        foreach (var chunk in ranked)
        {
            var text = chunk.Chunk.Text;
            if (context.Length + text.Length > budget) break;
            used.Add(chunk);
            context.Append($"[{used.Count}] ")
                .Append(text).Append("\n\n");
        }

        var user = $"""
            <sources>
            {context.ToString().TrimEnd()}
            </sources>
            <question>{question}</question>
            """;
        return new(
            [new(ChatRole.System, System),
             new(ChatRole.User, user)],
            used);
    }
}
