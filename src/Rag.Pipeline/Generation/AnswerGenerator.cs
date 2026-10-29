using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Rag.Pipeline.Generation;

/// <summary>The only class that talks to the LLM. Ollama,
/// Azure OpenAI or a fake: IChatClient hides which.
/// </summary>
public sealed class AnswerGenerator(
    IChatClient chat, IOptions<GenerationOptions> options)
{
    public async Task<string> GenerateAsync(
        IEnumerable<ChatMessage> messages,
        CancellationToken ct = default)
    {
        var o = options.Value;
        var response = await chat.GetResponseAsync(messages,
            new ChatOptions
            {
                Temperature = o.Temperature,
                MaxOutputTokens = o.MaxOutputTokens
            }, ct);
        return response.Text.Trim();
    }
}
